using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;
using StudyProgress.Core.Models;

namespace StudyProgress.AndroidApp.Views;

public partial class SubjectDetailPage : ContentPage
{
    private readonly SubjectDetailViewModel _viewModel;

    public SubjectDetailPage(AppStateService state, SubjectItem subject)
    {
        InitializeComponent();
        _viewModel = new SubjectDetailViewModel(state, subject);
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}