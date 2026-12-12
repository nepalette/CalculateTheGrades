using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;

namespace StudyProgress.AndroidApp.Views;

public partial class ArchivePage : ContentPage
{
    private readonly ArchiveViewModel _viewModel;

    public ArchivePage(AppStateService state)
    {
        InitializeComponent();
        _viewModel = new ArchiveViewModel(state);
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