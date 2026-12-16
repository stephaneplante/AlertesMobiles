using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Serveur.Api.Controllers;
using System.Reflection;

namespace Serveur.Api.Tests;

public class OpenApiDocumentationTests
{
    [Fact]
    public void StreamAlarms_DeclaresSseResponseMetadata()
    {
        var method = typeof(AlarmsController).GetMethod(nameof(AlarmsController.StreamAlarms));

        Assert.NotNull(method);
        Assert.Contains(method.GetCustomAttributes<ProducesAttribute>(),
            attribute => attribute.ContentTypes.Contains("text/event-stream"));
        Assert.Contains(method.GetCustomAttributes<ProducesResponseTypeAttribute>(),
            attribute => attribute.StatusCode == StatusCodes.Status200OK);
        Assert.Contains(method.GetCustomAttributes<ProducesResponseTypeAttribute>(),
            attribute => attribute.StatusCode == StatusCodes.Status400BadRequest);
        Assert.Contains(method.GetCustomAttributes<ProducesResponseTypeAttribute>(),
            attribute => attribute.StatusCode == StatusCodes.Status406NotAcceptable);
    }

    [Fact]
    public void EmitAlarm_DeclaresAcceptedAndBadRequestMetadata()
    {
        var method = typeof(AlarmsController).GetMethod(nameof(AlarmsController.EmitAlarm));

        Assert.NotNull(method);
        Assert.Contains(method.GetCustomAttributes<ProducesResponseTypeAttribute>(),
            attribute => attribute.StatusCode == StatusCodes.Status202Accepted);
        Assert.Contains(method.GetCustomAttributes<ProducesResponseTypeAttribute>(),
            attribute => attribute.StatusCode == StatusCodes.Status400BadRequest);
    }

    [Fact]
    public void HealthGet_DeclaresSuccessAndUnavailableMetadata()
    {
        var method = typeof(HealthController).GetMethod(nameof(HealthController.Get));

        Assert.NotNull(method);
        Assert.Contains(method.GetCustomAttributes<ProducesResponseTypeAttribute>(),
            attribute => attribute.StatusCode == StatusCodes.Status200OK);
        Assert.Contains(method.GetCustomAttributes<ProducesResponseTypeAttribute>(),
            attribute => attribute.StatusCode == StatusCodes.Status503ServiceUnavailable);
    }
}
