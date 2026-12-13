using System.Threading.Channels;
using Serveur.Domain.Entities;

namespace Serveur.Domain.Interfaces
{
    /// <summary>
    /// Interface for managing active SSE client connections.
    /// </summary>
    public interface IConnectionManager
    {
        /// <summary>
        /// Registers a new client connection.
        /// </summary>
        /// <param name="clientId">Unique ID of the client.</param>
        /// <param name="writer">The writer associated with the connection to register.</param>
        void RegisterClient(Guid clientId, ChannelWriter<Alarm> writer);

        /// <summary>
        /// Deregisters a client connection.
        /// </summary>
        /// <param name="clientId">Unique ID of the client.</param>
        /// <param name="writer">The writer associated with the connection to deregister.</param>
        void DeregisterClient(Guid clientId, ChannelWriter<Alarm> writer);

        /// <summary>
        /// Pushes an alarm event to all connected clients, excluding the sender.
        /// </summary>
        /// <param name="alarm">The alarm message.</param>
        /// <returns>The count of recipients.</returns>
        int PublishAlarm(Alarm alarm);
    }
}
