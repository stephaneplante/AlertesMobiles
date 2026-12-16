using Serveur.Domain.Interfaces;
using Serveur.Application;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();

// Register ConnectionManager as a Singleton service (S1 dependency)
builder.Services.AddSingleton<IConnectionManager, ConnectionManager>(); 
builder.Services.AddSingleton<IAlarmService, AlarmService>();

// Configure the application pipeline
var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

// Map controllers, including AlarmStreamController
app.MapControllers();
app.MapOpenApi();

// Run the application
await app.RunAsync();

public partial class Program;
