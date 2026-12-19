namespace AlertesMobiles.Client.Android;

public partial class App : Microsoft.Maui.Controls.Application
{
	private readonly AppShell _appShell;

	public App(AppShell appShell)
	{
		InitializeComponent();
		_appShell = appShell;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(_appShell);
		window.Destroying += OnWindowDestroying;
		return window;
	}

	private async void OnWindowDestroying(object? sender, EventArgs e) =>
		await _appShell.StopAlarmStreamAsync();
}