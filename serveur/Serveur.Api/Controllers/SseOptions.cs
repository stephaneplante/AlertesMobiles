namespace Serveur.Api.Controllers;

public sealed class SseOptions
{
    public int HeartbeatIntervalSeconds { get; set; } = 15;
}
