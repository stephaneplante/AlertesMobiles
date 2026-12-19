using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Application;

public interface IAlarmNotifier
{
    Task<bool> RequestPermissionAsync();

    bool Notify(Alarme alarm);
}
