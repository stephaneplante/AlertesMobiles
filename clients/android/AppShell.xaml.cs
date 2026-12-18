namespace AlertesMobiles.Client.Android;

public partial class AppShell : Shell
{
	public AppShell(MainPage mainPage)
	{
		InitializeComponent();
		Items.Add(new ShellContent
		{
			Title = "Paramètres",
			Route = "MainPage",
			Content = mainPage
		});
	}
}
