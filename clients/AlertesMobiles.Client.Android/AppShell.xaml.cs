namespace AlertesMobiles.Client.Android;

public partial class AppShell : Shell
{
	private readonly MainPage _mainPage;

	public AppShell(MainPage mainPage)
	{
		InitializeComponent();
		_mainPage = mainPage;
		Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
		Items.Add(new ShellContent
		{
			Title = "Alertes mobiles",
			Route = "MainPage",
			Content = mainPage
		});
	}

	public Task StopAlarmStreamAsync() => _mainPage.StopAlarmStreamAsync();
}
