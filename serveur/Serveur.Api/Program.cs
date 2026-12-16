using Serveur.Domain.Interfaces;
using Serveur.Api.Controllers;
using Serveur.Application;
using Serveur.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services
    .AddOptions<SseOptions>()
    .Bind(builder.Configuration.GetSection("Sse"))
    .Validate(options => options.HeartbeatIntervalSeconds > 0,
        "Sse:HeartbeatIntervalSeconds must be greater than zero.")
    .Validate(options => options.ChannelCapacity > 0,
        "Sse:ChannelCapacity must be greater than zero.")
    .ValidateOnStart();

// Register ConnectionManager as a Singleton service (S1 dependency)
builder.Services.AddSingleton<IConnectionManager, ConnectionManager>(); 
builder.Services.AddSingleton<IAlarmService, AlarmService>();

// Configure the application pipeline
var app = builder.Build();

app.MapControllers();
app.MapOpenApi();

// Run the application
await app.RunAsync();
