using System.ComponentModel;
using System.Runtime.CompilerServices;
using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Application;

public sealed class ServerSettingsViewModel : INotifyPropertyChanged
{
    private readonly IServerAddressStore _addressStore;
    private readonly IHealthCheckClient _healthCheckClient;
    private readonly IAlarmStreamClient _alarmStreamClient;
    private readonly ClientId _clientId;
    private string _serverAddress;
    private string _statusMessage = string.Empty;
    private string _streamStatusMessage = string.Empty;
    private bool _isStatusError;
    private bool _isStreamStatusError;
    private bool _isBusy;
    private bool _isStreamRunning;
    private bool _isStreamConnected;
    private CancellationTokenSource? _streamCancellation;
    private Task? _streamTask;
    private Uri? _streamAddress;

    public ServerSettingsViewModel(
        IServerAddressStore addressStore,
        IHealthCheckClient healthCheckClient,
        IAlarmStreamClient alarmStreamClient,
        IClientIdentity clientIdentity)
    {
        _addressStore = addressStore;
        _healthCheckClient = healthCheckClient;
        _alarmStreamClient = alarmStreamClient;
        _clientId = clientIdentity.Id;
        ClientId = _clientId.ToString();
        _serverAddress = addressStore.GetAddress() ?? string.Empty;
        SaveCommand = new AsyncCommand(SaveAsync);
        TestConnectionCommand = new AsyncCommand(TestConnectionAsync, () => !IsBusy);
        DisconnectAlarmStreamCommand = new AsyncCommand(DisconnectAlarmStreamAsync, () => IsStreamRunning);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<Alarme>? AlarmReceived;

    public string ClientId { get; }

    public string ServerAddress
    {
        get => _serverAddress;
        set => SetProperty(ref _serverAddress, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatusMessage));
            }
        }
    }

    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    public string StreamStatusMessage
    {
        get => _streamStatusMessage;
        private set
        {
            if (SetProperty(ref _streamStatusMessage, value))
            {
                OnPropertyChanged(nameof(HasStreamStatusMessage));
            }
        }
    }

    public bool HasStreamStatusMessage => !string.IsNullOrEmpty(StreamStatusMessage);

    public bool IsStatusError
    {
        get => _isStatusError;
        private set => SetProperty(ref _isStatusError, value);
    }

    public bool IsStreamStatusError
    {
        get => _isStreamStatusError;
        private set => SetProperty(ref _isStreamStatusError, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                TestConnectionCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public AsyncCommand SaveCommand { get; }

    public AsyncCommand TestConnectionCommand { get; }

    public AsyncCommand DisconnectAlarmStreamCommand { get; }

    public bool IsStreamRunning
    {
        get => _isStreamRunning;
        private set
        {
            if (SetProperty(ref _isStreamRunning, value))
            {
                DisconnectAlarmStreamCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsStreamConnected
    {
        get => _isStreamConnected;
        private set => SetProperty(ref _isStreamConnected, value);
    }

    public async Task SaveAsync()
    {
        if (!ServerAddressValidator.TryParse(ServerAddress, out var address, out var error))
        {
            SetStatus(error, isError: true);
            return;
        }

        ServerAddress = address!.AbsoluteUri;
        _addressStore.SaveAddress(ServerAddress);
        SetStatus("L’adresse du serveur a été enregistrée.", isError: false);
        if (_streamAddress != address)
        {
            await DisconnectAlarmStreamAsync();
        }

        StartAlarmStream(address);
    }

    public void OnAppearing()
    {
        if (ServerAddressValidator.TryParse(_addressStore.GetAddress(), out var address, out _))
        {
            StartAlarmStream(address!);
        }
    }

    public async Task DisconnectAlarmStreamAsync()
    {
        var cancellation = _streamCancellation;
        if (cancellation is null)
        {
            SetStreamStatus("Déconnecté du flux d’alarmes.", isError: false);
            return;
        }

        _streamCancellation = null;
        IsStreamRunning = false;
        IsStreamConnected = false;
        SetStreamStatus("Déconnexion du flux d’alarmes…", isError: false);
        await cancellation.CancelAsync();
        try
        {
            if (_streamTask is not null)
            {
                await _streamTask;
            }
        }
        finally
        {
            cancellation.Dispose();
            _streamTask = null;
            _streamAddress = null;
            SetStreamStatus("Déconnecté du flux d’alarmes.", isError: false);
        }
    }

    public async Task TestConnectionAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (!ServerAddressValidator.TryParse(ServerAddress, out var address, out var error))
        {
            SetStatus(error, isError: true);
            return;
        }

        IsBusy = true;
        SetStatus("Test de connexion en cours…", isError: false);
        try
        {
            await _healthCheckClient.CheckAsync(address!);
            SetStatus("Connexion réussie : le serveur est disponible.", isError: false);
        }
        catch (HttpRequestException exception)
        {
            SetStatus($"Échec de la connexion au serveur : {exception.Message}", isError: true);
        }
        catch (TaskCanceledException)
        {
            SetStatus("Échec de la connexion : le délai d’attente est dépassé.", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SetStatus(string message, bool isError)
    {
        StatusMessage = message;
        IsStatusError = isError;
    }

    private void StartAlarmStream(Uri address)
    {
        if (_streamTask is { IsCompleted: false } || _streamAddress == address)
        {
            return;
        }

        var cancellation = new CancellationTokenSource();
        _streamCancellation = cancellation;
        _streamAddress = address;
        IsStreamRunning = true;
        IsStreamConnected = false;
        SetStreamStatus("Connexion au flux d’alarmes en cours…", isError: false);
        _streamTask = ListenForAlarmsAsync(address, cancellation);
    }

    private async Task ListenForAlarmsAsync(Uri address, CancellationTokenSource cancellation)
    {
        try
        {
            await _alarmStreamClient.ListenAsync(
                address,
                _clientId,
                alarm => AlarmReceived?.Invoke(alarm),
                () =>
                {
                    if (!cancellation.IsCancellationRequested)
                    {
                        IsStreamConnected = true;
                        SetStreamStatus("Connecté au flux d’alarmes.", isError: false);
                    }
                },
                cancellation.Token);

            if (!cancellation.IsCancellationRequested)
            {
                SetStreamStatus("Le flux d’alarmes a été fermé par le serveur.", isError: true);
            }
        }
        catch (HttpRequestException exception) when (!cancellation.IsCancellationRequested)
        {
            SetStreamStatus($"Échec de la connexion au flux d’alarmes : {exception.Message}", isError: true);
        }
        catch (IOException exception) when (!cancellation.IsCancellationRequested)
        {
            SetStreamStatus($"Le flux d’alarmes a été interrompu : {exception.Message}", isError: true);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (OperationCanceledException exception) when (!cancellation.IsCancellationRequested)
        {
            SetStreamStatus($"La connexion au flux d’alarmes a échoué : {exception.Message}", isError: true);
        }
        finally
        {
            if (ReferenceEquals(_streamCancellation, cancellation))
            {
                _streamCancellation = null;
                _streamAddress = null;
                IsStreamRunning = false;
                IsStreamConnected = false;
                cancellation.Dispose();
            }
        }
    }

    private void SetStreamStatus(string message, bool isError)
    {
        StreamStatusMessage = message;
        IsStreamStatusError = isError;
    }

    private bool SetProperty<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
