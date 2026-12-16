namespace Serveur.Api.Controllers;

public sealed class SseOptions
{
    public int HeartbeatIntervalSeconds { get; set; } = 15;
    public int ChannelCapacity { get; set; } = 100;
}
