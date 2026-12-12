using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;

namespace StudyProgress.AndroidApp.Views;

public partial class StatisticsPage : ContentPage
{
    private readonly StatisticsViewModel _viewModel;

    public StatisticsPage(AppStateService state)
    {
        InitializeComponent();
        _viewModel = new StatisticsViewModel(state);
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }

    private async void OnBackClicked(object? sender, EventArgs e) =>
        await Navigation.PopAsync();
}