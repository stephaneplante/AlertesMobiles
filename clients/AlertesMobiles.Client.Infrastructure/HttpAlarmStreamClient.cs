using System.Text;
using System.Text.Json;
using AlertesMobiles.Client.Application;
using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Infrastructure;

public sealed class HttpAlarmStreamClient(HttpClient httpClient) : IAlarmStreamClient
{
    public async Task ListenAsync(
        Uri serverAddress,
        ClientId clientId,
        Action<Alarme> alarmReceived,
        Action connected,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serverAddress);
        ArgumentNullException.ThrowIfNull(alarmReceived);
        ArgumentNullException.ThrowIfNull(connected);

        var endpoint = new Uri(
            serverAddress,
            $"/api/alarms/stream?clientId={Uri.EscapeDataString(clientId.ToString())}");
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Accept.ParseAdd("text/event-stream");

        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Le serveur a répondu avec le code HTTP {(int)response.StatusCode}.",
                inner: null,
                response.StatusCode);
        }

        connected();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var eventName = string.Empty;
        var data = new List<string>();

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                DispatchEvent(eventName, data, alarmReceived);
                eventName = string.Empty;
                data.Clear();
                continue;
            }

            if (line[0] == ':')
            {
                continue;
            }

            var separator = line.IndexOf(':');
            var field = separator < 0 ? line : line[..separator];
            var value = separator < 0 ? string.Empty : line[(separator + 1)..];
            if (value.StartsWith(' '))
            {
                value = value[1..];
            }

            if (field == "event")
            {
                eventName = value;
            }
            else if (field == "data")
            {
                data.Add(value);
            }
        }
    }

    private static void DispatchEvent(string eventName, List<string> data, Action<Alarme> alarmReceived)
    {
        if (eventName != "alarme" || data.Count == 0)
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(string.Join('\n', data));
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("clientId", out var clientIdElement) ||
                clientIdElement.ValueKind != JsonValueKind.String ||
                !ClientId.TryParse(clientIdElement.GetString(), out var clientId) ||
                !root.TryGetProperty("message", out var messageElement) ||
                messageElement.ValueKind != JsonValueKind.String)
            {
                return;
            }

            alarmReceived(new Alarme(clientId, messageElement.GetString()!));
        }
        catch (JsonException)
        {
        }
    }
}
