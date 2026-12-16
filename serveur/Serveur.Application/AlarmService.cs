using Serveur.Domain.Entities;
using Serveur.Domain.Interfaces;

namespace Serveur.Application;

public sealed class AlarmService(IConnectionManager connectionManager) : IAlarmService
{
    private readonly IConnectionManager _connectionManager = connectionManager;

    public int EmitAlarm(Alarm alarm)
    {
        ArgumentNullException.ThrowIfNull(alarm);

        if (alarm.ClientId == Guid.Empty)
        {
            throw new ArgumentException("Le clientId doit être un UUID valide.", nameof(alarm));
        }

        if (string.IsNullOrWhiteSpace(alarm.Message))
        {
            throw new ArgumentException("Le message de l'alarme est requis.", nameof(alarm));
        }

        if (alarm.Message.Length > Alarm.MaximumMessageLength)
        {
            throw new ArgumentException(
                $"Le message de l'alarme ne peut pas dépasser {Alarm.MaximumMessageLength} caractères.",
                nameof(alarm));
        }

        return _connectionManager.PublishAlarm(alarm);
    }
}
