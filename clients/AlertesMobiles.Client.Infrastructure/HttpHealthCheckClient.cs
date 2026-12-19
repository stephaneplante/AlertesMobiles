using AlertesMobiles.Client.Application;

namespace AlertesMobiles.Client.Infrastructure;

public sealed class HttpHealthCheckClient(HttpClient httpClient) : IHealthCheckClient
{
    public async Task CheckAsync(Uri serverAddress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serverAddress);

        var healthEndpoint = new Uri(serverAddress, "/health");
        using var response = await httpClient.GetAsync(healthEndpoint, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Le serveur a répondu avec le code HTTP {(int)response.StatusCode}.",
                inner: null,
                response.StatusCode);
        }
    }
}
