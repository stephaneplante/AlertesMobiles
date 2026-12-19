using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Application;

public interface IAlarmStreamClient
{
    Task ListenAsync(
        Uri serverAddress,
        ClientId clientId,
        Action<Alarme> alarmReceived,
        Action connected,
        CancellationToken cancellationToken = default);
}
