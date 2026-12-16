using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Serveur.Domain.Entities;
using Serveur.Domain.Interfaces;

namespace Serveur.Infrastructure;

/// <summary>
/// Manages the real-time connections for alarm push (SSE).
/// Stores a channel writer for each connected client ID.
/// </summary>
public class ConnectionManager : IConnectionManager
{
    private readonly ILogger<ConnectionManager> _logger;
    private readonly ConcurrentDictionary<Guid, List<ChannelWriter<Alarm>>> _clientChannels = new();
    private readonly Lock _lock = new();

    public ConnectionManager(ILogger<ConnectionManager> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public void RegisterClient(Guid clientId, ChannelWriter<Alarm> writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        lock (_lock)
        {
            if (!_clientChannels.ContainsKey(clientId))
            {
                _clientChannels[clientId] = [];
            }
            _clientChannels[clientId].Add(writer);
        }

        _logger.LogInformation("Client {ClientId} registered successfully.", clientId);
    }

    public void DeregisterClient(Guid clientId, ChannelWriter<Alarm> writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        lock (_lock)
        {
            if (_clientChannels.TryGetValue(clientId, out var writers))
            {
                writers.Remove(writer);
                if (writers.Count == 0)
                {
                    _clientChannels.TryRemove(clientId, out _);
                }
            }
        }
        writer.TryComplete();
        _logger.LogInformation("Client {ClientId} deregistered.", clientId);
    }

    public int PublishAlarm(Alarm alarm)
    {
        int recipientCount = 0;
        List<KeyValuePair<Guid, List<ChannelWriter<Alarm>>>> snapshot;
        lock (_lock)
        {
            snapshot = [.. _clientChannels];
        }

        foreach (var currentClientId in snapshot.Select(kvp => kvp.Key))
        {
            if (currentClientId == alarm.ClientId)
            {
                continue;
            }

            List<ChannelWriter<Alarm>> writersSnapshot;
            lock (_lock)
            {
                if (_clientChannels.TryGetValue(currentClientId, out var writers))
                {
                    writersSnapshot = [.. writers];
                }
                else
                {
                    continue;
                }
            }

            foreach (var writer in writersSnapshot)
            {
                if (writer.TryWrite(alarm))
                {
                    recipientCount++;
                }
                else
                {
                    DeregisterClient(currentClientId, writer);
                }
            }
        }

        return recipientCount;
    }
}
