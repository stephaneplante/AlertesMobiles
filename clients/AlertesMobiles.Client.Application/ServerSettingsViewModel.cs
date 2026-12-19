using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AlertesMobiles.Client.Application;

public sealed class ServerSettingsViewModel : INotifyPropertyChanged
{
    private readonly IServerAddressStore _addressStore;
    private readonly IHealthCheckClient _healthCheckClient;
    private string _serverAddress;
    private string _statusMessage = string.Empty;
    private bool _isStatusError;
    private bool _isBusy;

    public ServerSettingsViewModel(
        IServerAddressStore addressStore,
        IHealthCheckClient healthCheckClient,
        IClientIdentity clientIdentity)
    {
        _addressStore = addressStore;
        _healthCheckClient = healthCheckClient;
        ClientId = clientIdentity.Id.ToString();
        _serverAddress = addressStore.GetAddress() ?? string.Empty;
        SaveCommand = new AsyncCommand(SaveAsync);
        TestConnectionCommand = new AsyncCommand(TestConnectionAsync, () => !IsBusy);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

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

    public bool IsStatusError
    {
        get => _isStatusError;
        private set => SetProperty(ref _isStatusError, value);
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

    public Task SaveAsync()
    {
        if (!ServerAddressValidator.TryParse(ServerAddress, out var address, out var error))
        {
            SetStatus(error, isError: true);
            return Task.CompletedTask;
        }

        ServerAddress = address!.AbsoluteUri;
        _addressStore.SaveAddress(ServerAddress);
        SetStatus("L’adresse du serveur a été enregistrée.", isError: false);
        return Task.CompletedTask;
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
