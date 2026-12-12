using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;

namespace StudyProgress.AndroidApp.Views;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage(AppStateService state)
    {
        InitializeComponent();
        _viewModel = new SettingsViewModel(state);
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }

    private void OnRoundToggled(object? sender, ToggledEventArgs e)
    {
        if (e.Value != _viewModel.RoundSubjectAverage)
        {
            _viewModel.ToggleRoundSubjectAverageCommand.Execute(null);
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}