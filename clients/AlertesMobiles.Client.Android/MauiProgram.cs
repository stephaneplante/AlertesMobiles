#if DEBUG && MAUI_DEVFLOW
using Microsoft.Maui.DevFlow.Agent;
#endif
using Microsoft.Extensions.Logging;
using AlertesMobiles.Client.Application;
using AlertesMobiles.Client.Infrastructure;

namespace AlertesMobiles.Client.Android;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureServices()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

#if DEBUG && MAUI_DEVFLOW
		builder.AddMauiDevFlowAgent();
#endif

		var app = builder.Build();
		_ = app.Services.GetRequiredService<IClientIdentity>();
		return app;
	}

	private static MauiAppBuilder ConfigureServices(this MauiAppBuilder builder)
	{
		builder.Services.AddSingleton<IClientIdStore, PreferencesClientIdStore>();
		builder.Services.AddSingleton<IClientIdentity, ClientIdentity>();
		builder.Services.AddSingleton<IServerAddressStore, PreferencesServerAddressStore>();
		builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(5) });
		builder.Services.AddSingleton<IHealthCheckClient, HttpHealthCheckClient>();
		builder.Services.AddSingleton<IAlarmStreamClient>(_ =>
			new HttpAlarmStreamClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }));
		builder.Services.AddSingleton<IAlarmNotifier, AndroidAlarmNotifier>();
		builder.Services.AddSingleton<IUiDispatcher, AndroidUiDispatcher>();
		builder.Services.AddSingleton<ServerSettingsViewModel>();
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<AppShell>();
		return builder;
	}
}
