using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Serveur.Api.Controllers;
using Serveur.Application;
using Serveur.Domain.Interfaces;
using System.Text;
using Serveur.Domain.Entities;
using System.Threading.Channels;

namespace Serveur.Api.Tests.Controllers;

public class AlarmsControllerTests
{
    [Fact]
    public void EmitAlarm_WithValidAlarm_ReturnsAcceptedWithRecipientCount()
    {
        var manager = new Mock<IConnectionManager>();
        var alarmService = new Mock<IAlarmService>();
        alarmService
            .Setup(service => service.EmitAlarm(It.IsAny<Alarm>()))
            .Returns(1);
        var alarm = new Alarm
        {
            ClientId = Guid.NewGuid(),
            Message = "Test alarm"
        };
        var controller = new AlarmsController(manager.Object, alarmService.Object);
        var context = new DefaultHttpContext();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = context
        };

        var result = controller.EmitAlarm(alarm);

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.Equal(StatusCodes.Status202Accepted, accepted.StatusCode);
        Assert.NotNull(accepted.Value);
        Assert.Equal(1, accepted.Value.GetType().GetProperty("recipientCount")?.GetValue(accepted.Value));
        alarmService.Verify(service => service.EmitAlarm(alarm), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmitAlarm_WithMissingMessage_ReturnsBadRequest(string? message)
    {
        var manager = new Mock<IConnectionManager>();
        var alarmService = new Mock<IAlarmService>();
        var controller = new AlarmsController(manager.Object, alarmService.Object);

        var result = controller.EmitAlarm(new Domain.Entities.Alarm
        {
            ClientId = Guid.NewGuid(),
            Message = message ?? string.Empty
        });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
        Assert.NotNull(badRequest.Value);
        Assert.Contains("message", badRequest.Value.ToString(), StringComparison.OrdinalIgnoreCase);
        alarmService.Verify(
            service => service.EmitAlarm(It.IsAny<Alarm>()),
            Times.Never);
    }

    [Fact]
    public void EmitAlarm_WithNoRecipients_ReturnsAcceptedWithZero()
    {
        var manager = new Mock<IConnectionManager>();
        var alarmService = new Mock<IAlarmService>();
        alarmService
            .Setup(service => service.EmitAlarm(It.IsAny<Alarm>()))
            .Returns(0);
        var controller = new AlarmsController(manager.Object, alarmService.Object);

        var result = controller.EmitAlarm(new Domain.Entities.Alarm
        {
            ClientId = Guid.NewGuid(),
            Message = "Test alarm"
        });

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.NotNull(accepted.Value);
        Assert.Equal(0, accepted.Value.GetType().GetProperty("recipientCount")?.GetValue(accepted.Value));
        alarmService.Verify(
            service => service.EmitAlarm(It.IsAny<Alarm>()),
            Times.Once);
    }

    [Fact]
    public async Task StreamAlarms_WithValidUuid_ReturnsSseHeadersAndPushesEvent()
    {
        var manager = new Mock<IConnectionManager>();
        ChannelWriter<Alarm>? registeredWriter = null;
        manager
            .Setup(connectionManager => connectionManager.RegisterClient(
                It.IsAny<Guid>(),
                It.IsAny<ChannelWriter<Alarm>>()))
            .Callback<Guid, ChannelWriter<Alarm>>((_, writer) => registeredWriter = writer);
        var controller = new AlarmsController(manager.Object, Mock.Of<IAlarmService>());
        var context = new DefaultHttpContext();
        context.Request.Headers.Accept = "text/event-stream";
        context.Response.Body = new MemoryStream();

        using var cancellation = new CancellationTokenSource();
        context.RequestAborted = cancellation.Token;
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = context
        };

        var streamTask = controller.StreamAlarms("11111111-1111-1111-1111-111111111111");

        await WaitUntilAsync(() => context.Response.StatusCode == StatusCodes.Status200OK);

        Assert.Equal("text/event-stream", context.Response.ContentType);
        Assert.Equal("no-cache", context.Response.Headers.CacheControl);

        await WaitUntilAsync(() => registeredWriter is not null);
        Assert.True(registeredWriter!.TryWrite(
            new Alarm
            {
                ClientId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Message = "Test alarm"
            }));

        await WaitUntilAsync(() =>
        {
            context.Response.Body.Position = 0;
            using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true);
            return reader.ReadToEnd().Contains("event: alarme", StringComparison.Ordinal);
        });

        await cancellation.CancelAsync();
        await streamTask;
        manager.Verify(connectionManager => connectionManager.RegisterClient(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            It.IsAny<ChannelWriter<Alarm>>()), Times.Once);
        manager.Verify(connectionManager => connectionManager.DeregisterClient(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            registeredWriter), Times.Once);
    }

    [Theory]
    [InlineData("not-a-uuid")]
    [InlineData("")]
    public async Task StreamAlarms_WithInvalidUuid_ReturnsBadRequest(string clientId)
    {
        var manager = new Mock<IConnectionManager>();
        var controller = new AlarmsController(manager.Object, Mock.Of<IAlarmService>());
        var context = new DefaultHttpContext();
        context.Request.Headers.Accept = "text/event-stream";
        context.Response.Body = new MemoryStream();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = context
        };

        await controller.StreamAlarms(clientId);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true);
        Assert.Contains("valid UUID", await reader.ReadToEndAsync());
        manager.Verify(connectionManager => connectionManager.RegisterClient(
            It.IsAny<Guid>(),
            It.IsAny<ChannelWriter<Alarm>>()), Times.Never);
    }

    [Fact]
    public async Task StreamAlarms_WithWrongAcceptHeader_ReturnsNotAcceptable()
    {
        var manager = new Mock<IConnectionManager>();
        var controller = new AlarmsController(manager.Object, Mock.Of<IAlarmService>());
        var context = new DefaultHttpContext();
        context.Request.Headers.Accept = "application/json";
        context.Response.Body = new MemoryStream();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = context
        };

        await controller.StreamAlarms("11111111-1111-1111-1111-111111111111");

        Assert.Equal(StatusCodes.Status406NotAcceptable, context.Response.StatusCode);
        manager.Verify(connectionManager => connectionManager.RegisterClient(
            It.IsAny<Guid>(),
            It.IsAny<ChannelWriter<Alarm>>()), Times.Never);
    }

    private static async Task WaitUntilAsync(Func<bool> predicate)
    {
        var timeout = DateTime.UtcNow.AddSeconds(2);
        while (!predicate())
        {
            if (DateTime.UtcNow >= timeout)
            {
                throw new TimeoutException("The stream did not reach the expected state.");
            }

            await Task.Delay(10);
        }
    }
}
