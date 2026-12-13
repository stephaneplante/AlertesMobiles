using Serveur.Domain.Entities;
using Serveur.Domain.Interfaces;
using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Serveur.Application
{
    /// <summary>
    /// Manages the real-time connections for alarm push (SSE).
    /// Stores a channel writer for each connected client ID.
    /// </summary>
    public class ConnectionManager : IConnectionManager
    {
        // Concurrent dictionary to store client IDs and a list of their output channels (writers).
        private readonly ConcurrentDictionary<Guid, List<ChannelWriter<Alarm>>> _clientChannels = new();
        private readonly Lock _lock = new();

        private static Guid NormalizeClientId(string clientId)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new ArgumentException("Client ID is required.", nameof(clientId));
            }

            if (!Guid.TryParse(clientId, out var guid))
            {
                throw new ArgumentException("Client ID must be a valid UUID.", nameof(clientId));
            }

            return guid;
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

            Console.WriteLine($"[ConnectionManager] Client {clientId} registered successfully.");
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
            Console.WriteLine($"[ConnectionManager] Client {clientId} deregistered.");
        }

        public int PublishAlarm(Alarm alarm)
        {
            int recipientCount = 0;

            // Snapshot of the dictionary to iterate over safely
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

                // Take a snapshot of the writers for this client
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
                        // If writing fails, the channel is likely closed/completed.
                        // We should clean up this broken connection.
                        DeregisterClient(currentClientId, writer);
                    }
                }
            }

            return recipientCount;
        }
    }
}
