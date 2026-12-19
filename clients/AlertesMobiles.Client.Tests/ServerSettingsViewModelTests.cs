using System.Net;
using System.Net.Http;
using AlertesMobiles.Client.Application;
using AlertesMobiles.Client.Domain;
using AlertesMobiles.Client.Infrastructure;
using Xunit;

namespace AlertesMobiles.Client.Tests;

public sealed class ServerSettingsViewModelTests
{
    [Fact]
    public void Constructor_LoadsPreviouslySavedAddress()
    {
        var store = new InMemoryServerAddressStore();
        store.SaveAddress("http://192.168.1.50:5000/");

        var viewModel = CreateViewModel(store);

        Assert.Equal("http://192.168.1.50:5000/", viewModel.ServerAddress);
    }

    [Fact]
    public void Constructor_ExposesClientIdForInformation()
    {
        var clientId = ClientId.New();
        var viewModel = CreateViewModel(
            new InMemoryServerAddressStore(),
            clientIdentity: new FakeClientIdentity(clientId));

        Assert.Equal(clientId.ToString(), viewModel.ClientId);
    }

    [Fact]
    public async Task OnAppearing_WithSavedAddress_OpensAlarmStreamForThisClient()
    {
        var clientId = ClientId.New();
        var streamClient = new FakeAlarmStreamClient(blockUntilCancelled: true);
        var viewModel = CreateViewModel(
            new InMemoryServerAddressStore("http://192.168.1.50:5000/"),
            alarmStreamClient: streamClient,
            clientIdentity: new FakeClientIdentity(clientId));

        viewModel.OnAppearing();

        Assert.Equal(new Uri("http://192.168.1.50:5000/"), streamClient.Address);
        Assert.Equal(clientId, streamClient.ClientId);
        Assert.True(viewModel.IsStreamRunning);
        await viewModel.DisconnectAlarmStreamAsync();
        Assert.True(streamClient.CancellationToken.IsCancellationRequested);
    }

    [Fact]
    public async Task SaveAsync_WithValidAddress_OpensAlarmStream()
    {
        var streamClient = new FakeAlarmStreamClient(blockUntilCancelled: true);
        var viewModel = CreateViewModel(
            new InMemoryServerAddressStore(),
            alarmStreamClient: streamClient);
        viewModel.ServerAddress = "http://192.168.1.50:5000";

        await viewModel.SaveAsync();

        Assert.Equal(new Uri("http://192.168.1.50:5000/"), streamClient.Address);
        await viewModel.DisconnectAlarmStreamAsync();
    }

    [Theory]
    [InlineData("http://192.168.1.50:5000")]
    [InlineData("https://alertes.local")]
    public async Task SaveAsync_WithHttpOrHttpsAddress_PersistsNormalizedAddress(string address)
    {
        var store = new InMemoryServerAddressStore();
        var viewModel = CreateViewModel(store);
        viewModel.ServerAddress = $"  {address}  ";

        await viewModel.SaveAsync();

        Assert.Equal(address.TrimEnd('/') + "/", store.Address);
        Assert.Contains("enregistrée", viewModel.StatusMessage, StringComparison.OrdinalIgnoreCase);
        Assert.False(viewModel.IsStatusError);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ftp://192.168.1.50")]
    [InlineData("192.168.1.50:5000")]
    [InlineData("http://")]
    [InlineData("http://192.168.1.50/path")]
    public async Task SaveAsync_WithInvalidAddress_DoesNotPersistAndExplainsError(string address)
    {
        var store = new InMemoryServerAddressStore();
        var viewModel = CreateViewModel(store);
        viewModel.ServerAddress = address;

        await viewModel.SaveAsync();

        Assert.Null(store.Address);
        Assert.True(viewModel.IsStatusError);
        Assert.Contains("http://", viewModel.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TestConnectionAsync_WithValidAddress_ReportsSuccess()
    {
        var healthCheck = new FakeHealthCheckClient();
        var viewModel = CreateViewModel(new InMemoryServerAddressStore(), healthCheck);
        viewModel.ServerAddress = "http://192.168.1.50:5000";

        await viewModel.TestConnectionAsync();

        Assert.Equal(new Uri("http://192.168.1.50:5000/"), healthCheck.Address);
        Assert.Contains("réussie", viewModel.StatusMessage, StringComparison.OrdinalIgnoreCase);
        Assert.False(viewModel.IsStatusError);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task TestConnectionAsync_WithInvalidAddress_DoesNotCallHealthCheck()
    {
        var healthCheck = new FakeHealthCheckClient();
        var viewModel = CreateViewModel(new InMemoryServerAddressStore(), healthCheck);
        viewModel.ServerAddress = "file:///tmp/server";

        await viewModel.TestConnectionAsync();

        Assert.Null(healthCheck.Address);
        Assert.True(viewModel.IsStatusError);
    }

    [Fact]
    public async Task TestConnectionAsync_WhenRequestFails_ReportsFailureAndClearsBusyState()
    {
        var healthCheck = new FakeHealthCheckClient
        {
            Exception = new HttpRequestException("Serveur inaccessible.")
        };
        var viewModel = CreateViewModel(new InMemoryServerAddressStore(), healthCheck);
        viewModel.ServerAddress = "http://192.168.1.50:5000";

        await viewModel.TestConnectionAsync();

        Assert.True(viewModel.IsStatusError);
        Assert.Contains("inaccessible", viewModel.StatusMessage, StringComparison.OrdinalIgnoreCase);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task TestConnectionAsync_WhenHttpResponseIsUnsuccessful_ReportsFailure()
    {
        var handler = new StaticResponseHandler(HttpStatusCode.ServiceUnavailable);
        var client = new HttpClient(handler);
        var healthCheck = new HttpHealthCheckClient(client);
        var viewModel = CreateViewModel(new InMemoryServerAddressStore(), healthCheck);
        viewModel.ServerAddress = "http://192.168.1.50:5000";

        await viewModel.TestConnectionAsync();

        Assert.Equal(new Uri("http://192.168.1.50:5000/health"), handler.RequestUri);
        Assert.True(viewModel.IsStatusError);
        Assert.Contains("503", viewModel.StatusMessage, StringComparison.Ordinal);
    }

    private static ServerSettingsViewModel CreateViewModel(
        IServerAddressStore store,
        IHealthCheckClient? healthCheck = null,
        IAlarmStreamClient? alarmStreamClient = null,
        IClientIdentity? clientIdentity = null) =>
        new(
            store,
            healthCheck ?? new FakeHealthCheckClient(),
            alarmStreamClient ?? new FakeAlarmStreamClient(),
            clientIdentity ?? new FakeClientIdentity(ClientId.New()));

    private sealed class InMemoryServerAddressStore(string? address = null) : IServerAddressStore
    {
        public string? Address { get; private set; } = address;

        public string? GetAddress() => Address;

        public void SaveAddress(string address) => Address = address;
    }

    private sealed class FakeHealthCheckClient : IHealthCheckClient
    {
        public Uri? Address { get; private set; }
        public Exception? Exception { get; init; }

        public Task CheckAsync(Uri serverAddress, CancellationToken cancellationToken = default)
        {
            Address = serverAddress;
            return Exception is null ? Task.CompletedTask : Task.FromException(Exception);
        }
    }

    private sealed class FakeAlarmStreamClient(bool blockUntilCancelled = false) : IAlarmStreamClient
    {
        public Uri? Address { get; private set; }
        public ClientId ClientId { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task ListenAsync(
            Uri serverAddress,
            ClientId clientId,
            Action<Alarme> alarmReceived,
            Action connected,
            CancellationToken cancellationToken = default)
        {
            Address = serverAddress;
            ClientId = clientId;
            CancellationToken = cancellationToken;
            connected();
            return blockUntilCancelled
                ? Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)
                : Task.CompletedTask;
        }
    }

    private sealed class FakeClientIdentity(ClientId id) : IClientIdentity
    {
        public ClientId Id { get; } = id;
    }

    private sealed class StaticResponseHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(statusCode));
        }
    }
}
