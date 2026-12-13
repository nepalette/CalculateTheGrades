using System.Globalization;
using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;
using StudyProgress.AndroidApp.Views;

namespace StudyProgress.AndroidApp;

public partial class MainPage : ContentPage
{
    private readonly AppStateService _state;
    private readonly MainViewModel _viewModel;

    public MainPage(AppStateService state)
    {
        InitializeComponent();
        _state = state;
        _viewModel = new MainViewModel(state);
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.RefreshAll();
    }

    private void OnFabPointerPressed(object? sender, PointerEventArgs e)
    {
        if (sender is Image img)
            img.Source = "fabpressed.png";
    }

    private void OnFabPointerReleased(object? sender, PointerEventArgs e)
    {
        if (sender is Image img)
            img.Source = "fabregular.png";
    }

    private async void OnFabTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not Image img)
            return;

        img.Source = "fabpressed.png";
        await Task.Delay(120);
        img.Source = "fabregular.png";
    }

    private async void OnDeadlineCardTapped(object? sender, TappedEventArgs e)
    {
        DateTime current = _state.Workspace.Settings.GoalDeadline ?? DateTime.Today.AddDays(30);

        string? input = await DisplayPromptAsync(
            _state.Localization["Days"],
            "YYYY-MM-DD",
            _state.Localization["Save"],
            _state.Localization["Cancel"],
            initialValue: current.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            keyboard: Keyboard.Text);

        if (!string.IsNullOrWhiteSpace(input) &&
            DateTime.TryParseExact(
                input.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime parsedDate))
        {
            _state.Workspace.Settings.GoalDeadline = parsedDate.Date;
            _state.Save();
            _viewModel.RefreshAll();
        }
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new SettingsPage(_state));

    private async void OnArchiveClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new ArchivePage(_state));

    private async void OnStatisticsClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new StatisticsPage(_state));

    private async void OnAssistantClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new AssistantPage(_state));

    private async void OnSubjectTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is SubjectCardItem item)
        {
            if (_viewModel.IsSelectionMode)
            {
                _viewModel.ToggleSelectSubjectCommand.Execute(item);
                return;
            }

            await Navigation.PushAsync(new SubjectDetailPage(_state, item.Subject));
        }
    }
}