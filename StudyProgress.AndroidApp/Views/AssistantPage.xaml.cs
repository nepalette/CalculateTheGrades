using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;

namespace StudyProgress.AndroidApp.Views;

public partial class AssistantPage : ContentPage
{
    private readonly AssistantViewModel _viewModel;

    public AssistantPage(AppStateService state)
    {
        InitializeComponent();
        _viewModel = new AssistantViewModel(state);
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