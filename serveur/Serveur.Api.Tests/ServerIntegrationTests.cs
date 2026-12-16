using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace Serveur.Api.Tests;

public class ServerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ServerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task PostAlarm_WithValidPayload_ReturnsAccepted()
    {
        var payload = new
        {
            clientId = Guid.NewGuid(),
            message = "Test alarm"
        };

        var response = await _client.PostAsJsonAsync("/api/alarms", payload);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Contains("\"recipientCount\":0", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PostAlarm_WithMissingMessage_ReturnsBadRequest()
    {
        var payload = new
        {
            clientId = Guid.NewGuid(),
            message = ""
        };

        var response = await _client.PostAsJsonAsync("/api/alarms", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostAlarm_WithMessageOverMaximumLength_ReturnsBadRequest()
    {
        var payload = new
        {
            clientId = Guid.NewGuid(),
            message = new string('a', Serveur.Domain.Entities.Alarm.MaximumMessageLength + 1)
        };

        var response = await _client.PostAsJsonAsync("/api/alarms", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetHealth_ReturnsOkWithStatus()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"status\":\"Healthy\"", await response.Content.ReadAsStringAsync());
    }
}
