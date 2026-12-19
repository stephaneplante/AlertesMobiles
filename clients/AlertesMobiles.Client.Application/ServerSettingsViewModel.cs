using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Application;

public sealed class ServerSettingsViewModel : INotifyPropertyChanged
{
    private static readonly TimeSpan[] ReconnectDelays =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10)
    ];

    private readonly IServerAddressStore _addressStore;
    private readonly IHealthCheckClient _healthCheckClient;
    private readonly IAlarmStreamClient _alarmStreamClient;
    private readonly IAlarmNotifier _alarmNotifier;
    private readonly IUiDispatcher _uiDispatcher;
    private readonly ClientId _clientId;
    private string _serverAddress;
    private string _statusMessage = string.Empty;
    private string _streamStatusMessage = string.Empty;
    private string _latestAlarmMessage = string.Empty;
    private string _notificationStatusMessage = string.Empty;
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
        IClientIdentity clientIdentity,
        IAlarmNotifier alarmNotifier,
        IUiDispatcher uiDispatcher)
    {
        _addressStore = addressStore;
        _healthCheckClient = healthCheckClient;
        _alarmStreamClient = alarmStreamClient;
        _alarmNotifier = alarmNotifier;
        _uiDispatcher = uiDispatcher;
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

    public bool HasConfiguredServerAddress =>
        ServerAddressValidator.TryParse(_addressStore.GetAddress(), out _, out _);

    public ObservableCollection<Alarme> AlarmHistory { get; } = [];

    public string LatestAlarmMessage
    {
        get => _latestAlarmMessage;
        private set
        {
            if (SetProperty(ref _latestAlarmMessage, value))
            {
                OnPropertyChanged(nameof(HasLatestAlarm));
            }
        }
    }

    public bool HasLatestAlarm => !string.IsNullOrEmpty(LatestAlarmMessage);

    public string NotificationStatusMessage
    {
        get => _notificationStatusMessage;
        private set
        {
            if (SetProperty(ref _notificationStatusMessage, value))
            {
                OnPropertyChanged(nameof(HasNotificationStatusMessage));
            }
        }
    }

    public bool HasNotificationStatusMessage => !string.IsNullOrEmpty(NotificationStatusMessage);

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

    public async Task RequestNotificationPermissionAsync()
    {
        var permissionGranted = await _alarmNotifier.RequestPermissionAsync();
        NotificationStatusMessage = permissionGranted
            ? string.Empty
            : "Les notifications sont désactivées. Autorisez-les dans les paramètres Android pour recevoir les alarmes en arrière-plan.";
    }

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
            return;
        }

        SetStreamStatus("Aucune adresse configurée. Veuillez configurer le serveur.", isError: false);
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
            await _healthCheckClient.CheckAsync(address!, _streamCancellation?.Token ?? CancellationToken.None);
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
        var retryAttempt = 0;
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                var disconnectReason = await TryListenForAlarmsAsync(address, cancellation);
                if (disconnectReason is null || cancellation.IsCancellationRequested)
                {
                    break;
                }

                var delay = ReconnectDelays[Math.Min(retryAttempt, ReconnectDelays.Length - 1)];
                retryAttempt = Math.Min(retryAttempt + 1, ReconnectDelays.Length - 1);
                _uiDispatcher.Dispatch(() =>
                {
                    if (!cancellation.IsCancellationRequested)
                    {
                        IsStreamConnected = false;
                        SetStreamStatus(
                            $"{disconnectReason} Nouvelle tentative dans {delay.TotalSeconds:0} s…",
                            isError: true);
                    }
                });
                await Task.Delay(delay, cancellation.Token);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // The operation was canceled, which is expected when disconnecting the stream.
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

    private async Task<string?> TryListenForAlarmsAsync(
        Uri address,
        CancellationTokenSource cancellation)
    {
        try
        {
            await _alarmStreamClient.ListenAsync(
                address,
                _clientId,
                ReceiveAlarm,
                () =>
                {
                    _uiDispatcher.Dispatch(() =>
                    {
                        if (!cancellation.IsCancellationRequested)
                        {
                            IsStreamConnected = true;
                            SetStreamStatus("Connecté au flux d’alarmes.", isError: false);
                        }
                    });
                },
                cancellation.Token);

            return cancellation.IsCancellationRequested
                ? null
                : "Le flux d’alarmes a été fermé par le serveur.";
        }
        catch (HttpRequestException exception) when (!cancellation.IsCancellationRequested)
        {
            return $"Échec de la connexion au flux d’alarmes : {exception.Message}";
        }
        catch (IOException exception) when (!cancellation.IsCancellationRequested)
        {
            return $"Le flux d’alarmes a été interrompu : {exception.Message}";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return null;
        }
        catch (OperationCanceledException exception) when (!cancellation.IsCancellationRequested)
        {
            return $"La connexion au flux d’alarmes a échoué : {exception.Message}";
        }
    }

    private void ReceiveAlarm(Alarme alarm)
    {
        var notificationPosted = _alarmNotifier.Notify(alarm);
        _uiDispatcher.Dispatch(() =>
        {
            AlarmHistory.Insert(0, alarm);
            LatestAlarmMessage = alarm.Message;
            if (!notificationPosted)
            {
                NotificationStatusMessage = "L’alarme a été reçue, mais la notification n’a pas pu être affichée. Vérifiez les autorisations Android.";
            }

            AlarmReceived?.Invoke(alarm);
        });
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
