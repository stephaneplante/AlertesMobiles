namespace AlertesMobiles.Client.Application;

public interface IHealthCheckClient
{
    Task CheckAsync(Uri serverAddress, CancellationToken cancellationToken = default);
}
