using Microsoft.AspNetCore.Mvc;
using System.Threading.Channels;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Serveur.Domain.Interfaces;
using Serveur.Domain.Entities;
using Serveur.Application;

namespace Serveur.Api.Controllers
{
    [ApiController]
    [Route("api/alarms")]
    public class AlarmsController : ControllerBase
    {
        private readonly IConnectionManager _connectionManager;
        private readonly IAlarmService _alarmeService;
        private readonly ILogger<AlarmsController> _logger;
        private readonly TimeSpan _heartbeatInterval;
        private readonly int _channelCapacity;

        public AlarmsController(
            IConnectionManager connectionManager,
            IAlarmService alarmeService,
            ILogger<AlarmsController> logger,
            IOptions<SseOptions> sseOptions)
        {
            _connectionManager = connectionManager;
            _alarmeService = alarmeService;
            _logger = logger;
            _heartbeatInterval = TimeSpan.FromSeconds(sseOptions.Value.HeartbeatIntervalSeconds);
            _channelCapacity = sseOptions.Value.ChannelCapacity;
        }

        [HttpPost]
        [ProducesResponseType(typeof(object), StatusCodes.Status202Accepted)]
        [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
        public IActionResult EmitAlarm([FromBody] Alarm? alarme)
        {
            if (alarme is null)
            {
                return BadRequest(new { error = "Le corps de la requête doit contenir clientId et message." });
            }

            if (alarme.ClientId == Guid.Empty)
            {
                return BadRequest(new { error = "Le clientId doit être un UUID valide." });
            }

            if (string.IsNullOrWhiteSpace(alarme.Message))
            {
                return BadRequest(new { error = "Le message de l'alarme est requis." });
            }

            var recipientCount = _alarmeService.EmitAlarm(alarme);
            return Accepted(new { recipientCount });
        }

        /// <summary>
        /// Opens a real-time alarm stream for a specific client ID.
        /// Endpoint: GET /api/alarms/stream?clientId={uuid}
        /// </summary>
        /// <param name="clientId">The unique identifier of the client device.</param>
        [HttpGet("stream")]
        [Produces("text/event-stream")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status406NotAcceptable)]
        public async Task StreamAlarms([FromQuery] string clientId)
        {
            if (string.IsNullOrWhiteSpace(clientId) ||
                !Guid.TryParseExact(clientId, "D", out var clientIdGuid))
            {
                HttpContext.Response.StatusCode = 400;
                await HttpContext.Response.WriteAsync("Client ID must be a valid UUID.");
                return;
            }

            if (!AcceptsEventStream(HttpContext.Request.Headers.Accept.ToString()))
            {
                HttpContext.Response.StatusCode = 406;
                await HttpContext.Response.WriteAsync("Accept must include text/event-stream.");
                return;
            }

            // Set necessary headers for SSE
            HttpContext.Response.ContentType = "text/event-stream";
            HttpContext.Response.Headers.CacheControl = "no-cache";
            HttpContext.Response.Headers.Connection = "keep-alive";
            HttpContext.Response.Headers["X-Accel-Buffering"] = "no";
            HttpContext.Response.StatusCode = 200;
            await HttpContext.Response.StartAsync(HttpContext.RequestAborted);
            await HttpContext.Response.Body.FlushAsync(HttpContext.RequestAborted);

            var channel = Channel.CreateBounded<Alarm>(new BoundedChannelOptions(_channelCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait
            });
            var writer = channel.Writer;
            var reader = channel.Reader;

            _connectionManager.RegisterClient(clientIdGuid, writer);

            try
            {
                using var heartbeatTimer = new PeriodicTimer(_heartbeatInterval);
                var readTask = reader.WaitToReadAsync(HttpContext.RequestAborted).AsTask();
                var heartbeatTask = heartbeatTimer.WaitForNextTickAsync(HttpContext.RequestAborted).AsTask();

                while (true)
                {
                    if (await Task.WhenAny(readTask, heartbeatTask) == heartbeatTask)
                    {
                        if (!await heartbeatTask)
                        {
                            break;
                        }

                        await HttpContext.Response.WriteAsync(
                            ": keep-alive\n\n",
                            HttpContext.RequestAborted);
                        await HttpContext.Response.Body.FlushAsync(HttpContext.RequestAborted);
                        heartbeatTask = heartbeatTimer
                            .WaitForNextTickAsync(HttpContext.RequestAborted)
                            .AsTask();
                        continue;
                    }

                    if (!await readTask)
                    {
                        break;
                    }

                    while (reader.TryRead(out var alarm))
                    {
                        var data = JsonSerializer.Serialize(new
                        {
                            clientId = alarm.ClientId,
                            message = alarm.Message
                        });

                        await HttpContext.Response.WriteAsync(
                            $"event: alarme\ndata: {data}\n\n",
                            HttpContext.RequestAborted);
                        await HttpContext.Response.Body.FlushAsync(HttpContext.RequestAborted);
                    }

                    readTask = reader.WaitToReadAsync(HttpContext.RequestAborted).AsTask();
                }
            }
            catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur pendant le flux SSE pour le client {ClientId}", clientIdGuid);
            }
            finally
            {
                _connectionManager.DeregisterClient(clientIdGuid, writer);
            }
        }

        private static bool AcceptsEventStream(string acceptHeader)
        {
            if (string.IsNullOrWhiteSpace(acceptHeader) ||
                !MediaTypeHeaderValue.TryParseList([acceptHeader], out var acceptedTypes) ||
                acceptedTypes is null)
            {
                return false;
            }

            return acceptedTypes.Any(mediaType =>
                string.Equals(
                    mediaType.MediaType.Value,
                    "text/event-stream",
                    StringComparison.OrdinalIgnoreCase) &&
                (!mediaType.Quality.HasValue || mediaType.Quality.Value > 0));
        }
    }
}
