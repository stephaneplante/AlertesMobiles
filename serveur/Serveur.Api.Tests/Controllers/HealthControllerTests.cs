using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serveur.Api.Controllers;

namespace Serveur.Api.Tests.Controllers;

public class HealthControllerTests
{
    [Fact]
    public async Task Get_WhenServiceIsHealthy_ReturnsOkWithStatus()
    {
        var healthCheckService = new Mock<HealthCheckService>();
        healthCheckService
            .Setup(service => service.CheckHealthAsync(
                It.IsAny<Func<HealthCheckRegistration, bool>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(HealthStatus.Healthy));
        var controller = new HealthController(healthCheckService.Object);

        var result = await controller.Get(CancellationToken.None);

        var response = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        Assert.Equal("Healthy", response.Value?.GetType().GetProperty("status")?.GetValue(response.Value));
    }

    [Fact]
    public async Task Get_WhenServiceIsUnhealthy_ReturnsServiceUnavailableWithStatus()
    {
        var healthCheckService = new Mock<HealthCheckService>();
        healthCheckService
            .Setup(service => service.CheckHealthAsync(
                It.IsAny<Func<HealthCheckRegistration, bool>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(HealthStatus.Unhealthy));
        var controller = new HealthController(healthCheckService.Object);

        var result = await controller.Get(CancellationToken.None);

        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", response.Value?.GetType().GetProperty("status")?.GetValue(response.Value));
    }

    [Fact]
    public async Task Get_WhenServiceIsDegraded_ReturnsServiceUnavailableWithStatus()
    {
        var healthCheckService = new Mock<HealthCheckService>();
        healthCheckService
            .Setup(service => service.CheckHealthAsync(
                It.IsAny<Func<HealthCheckRegistration, bool>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(HealthStatus.Degraded));
        var controller = new HealthController(healthCheckService.Object);

        var result = await controller.Get(CancellationToken.None);

        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, response.StatusCode);
        Assert.Equal("Degraded", response.Value?.GetType().GetProperty("status")?.GetValue(response.Value));
    }

    private static HealthReport CreateReport(HealthStatus status) =>
        new(new Dictionary<string, HealthReportEntry>(), status, TimeSpan.Zero);
}
