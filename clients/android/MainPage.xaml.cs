namespace AlertesMobiles.Client.Android;

public partial class MainPage : ContentPage
{
	public MainPage(AlertesMobiles.Client.Application.ServerSettingsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
