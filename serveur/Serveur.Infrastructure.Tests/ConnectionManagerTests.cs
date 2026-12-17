using Serveur.Domain.Entities;
using Serveur.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Threading.Channels;

namespace Serveur.Infrastructure.Tests
{
    public class ConnectionManagerTests
    {
        [Fact]
        public void RegisterClient_ShouldSupportMultipleChannelsForSameClientId()
        {
            var logger = new RecordingLogger<ConnectionManager>();
            var connectionManager = new ConnectionManager(logger);
            var clientId = Guid.NewGuid();
            var senderId = Guid.NewGuid();
            var first = Channel.CreateUnbounded<Alarm>();
            var second = Channel.CreateUnbounded<Alarm>();

            connectionManager.RegisterClient(clientId, first.Writer);
            connectionManager.RegisterClient(clientId, second.Writer);

            var alarm = new Alarm { ClientId = senderId, Message = "Test Alarm" };
            Assert.Equal(2, connectionManager.PublishAlarm(alarm));
            Assert.Equal(2, logger.Entries.Count);
            Assert.All(logger.Entries, entry => Assert.Equal(LogLevel.Information, entry.Level));
            Assert.All(logger.Entries, entry => Assert.Contains("registered successfully", entry.Message));
        }

        [Fact]
        public void DeregisterClient_ShouldRemoveOnlySelectedChannel()
        {
            var connectionManager = CreateConnectionManager();
            var clientId = Guid.NewGuid();
            var senderId = Guid.NewGuid();
            var first = Channel.CreateUnbounded<Alarm>();
            var second = Channel.CreateUnbounded<Alarm>();

            connectionManager.RegisterClient(clientId, first.Writer);
            connectionManager.RegisterClient(clientId, second.Writer);
            connectionManager.DeregisterClient(clientId, first.Writer);

            Assert.Equal(1, connectionManager.PublishAlarm(new Alarm { ClientId = senderId, Message = "Test" }));
        }

        [Fact]
        public async Task PublishAlarm_ShouldDeliverToAllRecipientsExceptSender()
        {
            var connectionManager = CreateConnectionManager();
            var senderId = Guid.NewGuid();
            var recipientId = Guid.NewGuid();
            var sender = Channel.CreateUnbounded<Alarm>();
            var recipient = Channel.CreateUnbounded<Alarm>();

            connectionManager.RegisterClient(senderId, sender.Writer);
            connectionManager.RegisterClient(recipientId, recipient.Writer);
            var alarm = new Alarm { ClientId = senderId, Message = "Test Alarm" };

            Assert.Equal(1, connectionManager.PublishAlarm(alarm));
            Assert.True(await recipient.Reader.WaitToReadAsync(TestContext.Current.CancellationToken));
            Assert.Equal(alarm, await recipient.Reader.ReadAsync(TestContext.Current.CancellationToken));
            Assert.False(sender.Reader.TryRead(out _));
        }

        [Fact]
        public void PublishAlarm_ShouldExcludeSenderRegardlessOfUuidCase()
        {
            var connectionManager = CreateConnectionManager();
            var senderId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var recipientId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var sender = Channel.CreateUnbounded<Alarm>();
            var recipient = Channel.CreateUnbounded<Alarm>();

            connectionManager.RegisterClient(senderId, sender.Writer);
            connectionManager.RegisterClient(recipientId, recipient.Writer);

            Assert.Equal(
                1,
                connectionManager.PublishAlarm(
                    new Alarm { ClientId = senderId, Message = "Test" }));
            Assert.False(sender.Reader.TryRead(out _));
            Assert.True(recipient.Reader.TryRead(out _));
        }

        private static ConnectionManager CreateConnectionManager() =>
            new(NullLogger<ConnectionManager>.Instance);

        private sealed class RecordingLogger<T> : ILogger<T>
        {
            public List<(LogLevel Level, string Message)> Entries { get; } = [];

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                    LogLevel logLevel,
                    EventId eventId,
                    TState state,
                    Exception? exception,
                    Func<TState, Exception?, string> formatter)
            {
                    Entries.Add((logLevel, formatter(state, exception)));
                }
            }
    }
}
