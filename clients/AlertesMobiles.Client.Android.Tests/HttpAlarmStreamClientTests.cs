using System.Net;
using System.Text;
using System.Text.Json;
using AlertesMobiles.Client.Domain;
using AlertesMobiles.Client.Infrastructure;
using Xunit;

namespace AlertesMobiles.Client.Tests;

public sealed class HttpAlarmStreamClientTests
{
    [Fact]
    public async Task ListenAsync_SendsSseRequestAndOnlyDispatchesValidAlarmEvents()
    {
        var clientId = ClientId.New();
        var alarmSenderId = ClientId.New();
        var body =
            "event: inconnu\ndata: {\"clientId\":\"not-an-id\",\"message\":\"Ignoré\"}\n\n" +
            "event: alarme\ndata: {not-json}\n\n" +
            "event: alarme\ndata: {\"clientId\":\"not-an-id\",\"message\":\"Ignoré\"}\n\n" +
            $"event: alarme\ndata: {JsonSerializer.Serialize(new { clientId = alarmSenderId.ToString(), message = "Alerte reçue" })}\n\n";
        var handler = new StaticResponseHandler(
            HttpStatusCode.OK,
            body);
        using var httpClient = new HttpClient(handler);
        var streamClient = new HttpAlarmStreamClient(httpClient);
        var alarms = new List<Alarme>();

        await streamClient.ListenAsync(
            new Uri("http://192.168.1.50:5000/"),
            clientId,
            alarms.Add,
            () => { },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal(
            new Uri($"http://192.168.1.50:5000/api/alarms/stream?clientId={clientId}"),
            handler.RequestUri);
        Assert.Equal("text/event-stream", handler.AcceptMediaType);
        Assert.Equal([new Alarme(alarmSenderId, "Alerte reçue")], alarms);
    }

    [Fact]
    public async Task ListenAsync_WhenServerRejectsRequest_ThrowsHttpRequestException()
    {
        using var httpClient = new HttpClient(new StaticResponseHandler(HttpStatusCode.ServiceUnavailable, string.Empty));
        var streamClient = new HttpAlarmStreamClient(httpClient);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            streamClient.ListenAsync(
                new Uri("http://192.168.1.50:5000/"),
                ClientId.New(),
                _ => { },
                () => { },
                TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.StatusCode);
    }

    private sealed class StaticResponseHandler(HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public Uri? RequestUri { get; private set; }
        public string? AcceptMediaType { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            RequestUri = request.RequestUri;
            AcceptMediaType = request.Headers.Accept.SingleOrDefault()?.MediaType;
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "text/event-stream")
            });
        }
    }
}
