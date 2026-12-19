namespace AlertesMobiles.Client.Android;

public partial class MainPage : ContentPage
{
	private readonly AlertesMobiles.Client.Application.ServerSettingsViewModel _viewModel;
	private bool _checkedInitialConfiguration;

	public MainPage(AlertesMobiles.Client.Application.ServerSettingsViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		BindingContext = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		_viewModel.OnAppearing();
		if (!_checkedInitialConfiguration)
		{
			_checkedInitialConfiguration = true;
			if (!_viewModel.HasConfiguredServerAddress)
			{
				await Shell.Current.GoToAsync(nameof(SettingsPage));
				return;
			}
		}

		if (_viewModel.HasConfiguredServerAddress)
		{
			await _viewModel.RequestNotificationPermissionAsync();
		}
	}

	private async void OnOpenSettingsClicked(object? sender, EventArgs e) =>
		await Shell.Current.GoToAsync(nameof(SettingsPage));

	public Task StopAlarmStreamAsync() => _viewModel.DisconnectAlarmStreamAsync();
}
