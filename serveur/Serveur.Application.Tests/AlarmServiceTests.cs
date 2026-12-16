using Serveur.Domain.Entities;
using Serveur.Domain.Interfaces;

namespace Serveur.Application.Tests;

public class AlarmServiceTests
{
    [Fact]
    public void EmitAlarm_WithValidAlarm_PublishesAlarmAndReturnsRecipientCount()
    {
        var connectionManager = new Mock<IConnectionManager>();
        connectionManager
            .Setup(manager => manager.PublishAlarm(It.IsAny<Alarm>()))
            .Returns(3);
        var service = new AlarmService(connectionManager.Object);
        var alarm = new Alarm
        {
            ClientId = Guid.NewGuid(),
            Message = "Test alarm"
        };

        var recipientCount = service.EmitAlarm(alarm);

        Assert.Equal(3, recipientCount);
        connectionManager.Verify(
            manager => manager.PublishAlarm(alarm),
            Times.Once);
    }

    [Fact]
    public void EmitAlarm_WithNoRecipients_ReturnsZero()
    {
        var connectionManager = new Mock<IConnectionManager>();
        connectionManager
            .Setup(manager => manager.PublishAlarm(It.IsAny<Alarm>()))
            .Returns(0);
        var service = new AlarmService(connectionManager.Object);

        var recipientCount = service.EmitAlarm(new Alarm
        {
            ClientId = Guid.NewGuid(),
            Message = "Test alarm"
        });

        Assert.Equal(0, recipientCount);
    }

    [Fact]
    public void EmitAlarm_WithNullAlarm_ThrowsArgumentNullException()
    {
        var service = new AlarmService(Mock.Of<IConnectionManager>());

        Assert.Throws<ArgumentNullException>(() => service.EmitAlarm(null!));
    }

    [Fact]
    public void EmitAlarm_WithEmptyClientId_ThrowsArgumentException()
    {
        var connectionManager = new Mock<IConnectionManager>();
        var service = new AlarmService(connectionManager.Object);

        var exception = Assert.Throws<ArgumentException>(() =>
            service.EmitAlarm(new Alarm
            {
                ClientId = Guid.Empty,
                Message = "Test alarm"
            }));

        Assert.Equal("alarm", exception.ParamName);
        connectionManager.Verify(
            manager => manager.PublishAlarm(It.IsAny<Alarm>()),
            Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmitAlarm_WithMissingMessage_ThrowsArgumentException(string message)
    {
        var connectionManager = new Mock<IConnectionManager>();
        var service = new AlarmService(connectionManager.Object);

        var exception = Assert.Throws<ArgumentException>(() =>
            service.EmitAlarm(new Alarm
            {
                ClientId = Guid.NewGuid(),
                Message = message
            }));

        Assert.Equal("alarm", exception.ParamName);
        connectionManager.Verify(
            manager => manager.PublishAlarm(It.IsAny<Alarm>()),
            Times.Never);
    }

    [Fact]
    public void EmitAlarm_WithMessageOverMaximumLength_ThrowsArgumentException()
    {
        var connectionManager = new Mock<IConnectionManager>();
        var service = new AlarmService(connectionManager.Object);

        Assert.Throws<ArgumentException>(() =>
            service.EmitAlarm(new Alarm
            {
                ClientId = Guid.NewGuid(),
                Message = new string('a', Alarm.MaximumMessageLength + 1)
            }));

        connectionManager.Verify(
            manager => manager.PublishAlarm(It.IsAny<Alarm>()),
            Times.Never);
    }
}
