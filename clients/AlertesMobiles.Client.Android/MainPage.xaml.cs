namespace AlertesMobiles.Client.Android;

public partial class MainPage : ContentPage
{
	private readonly AlertesMobiles.Client.Application.ServerSettingsViewModel _viewModel;

	public MainPage(AlertesMobiles.Client.Application.ServerSettingsViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		BindingContext = viewModel;
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_viewModel.OnAppearing();
	}

	public Task StopAlarmStreamAsync() => _viewModel.DisconnectAlarmStreamAsync();
}
