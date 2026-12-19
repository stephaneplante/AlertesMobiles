namespace AlertesMobiles.Client.Android;

public partial class SettingsPage : ContentPage
{
    public SettingsPage(AlertesMobiles.Client.Application.ServerSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void OnCloseClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync("..");
}
