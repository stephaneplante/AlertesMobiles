namespace AlertesMobiles.Client.Android;

public partial class AppShell : Shell
{
	private readonly MainPage _mainPage;

	public AppShell(MainPage mainPage)
	{
		InitializeComponent();
		_mainPage = mainPage;
		Items.Add(new ShellContent
		{
			Title = "Paramètres",
			Route = "MainPage",
			Content = mainPage
		});
	}

	public Task StopAlarmStreamAsync() => _mainPage.StopAlarmStreamAsync();
}
