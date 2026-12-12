using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;

namespace StudyProgress.AndroidApp.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly AppStateService _state;

    public SettingsViewModel(AppStateService state)
    {
        _state = state;
        _state.StateChanged += Refresh;
        _state.Localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Localization));
        Refresh();
    }

    public LocalizationService Localization => _state.Localization;

    [ObservableProperty]
    private GradingScale _gradingScale;

    [ObservableProperty]
    private DecimalPlacesMode _decimalPlaces;

    [ObservableProperty]
    private bool _roundSubjectAverage;

    [ObservableProperty]
    private AppThemeMode _theme;

    [ObservableProperty]
    private SubjectIndicatorMode _subjectIndicator;

    [ObservableProperty]
    private AppLanguage _language;

    [ObservableProperty]
    private string _deadlineText = string.Empty;

    public void Refresh()
    {
        var s = _state.Workspace.Settings;
        GradingScale = s.GradingScale;
        DecimalPlaces = s.DecimalPlaces;
        RoundSubjectAverage = s.RoundSubjectAverage;
        Theme = s.Theme;
        SubjectIndicator = s.SubjectIndicator;
        Language = s.Language;
        DeadlineText = s.GoalDeadline.HasValue
            ? s.GoalDeadline.Value.ToString("yyyy-MM-dd")
            : string.Empty;
    }

    [RelayCommand]
    private void SetGradingScale(GradingScale scale)
    {
        _state.Workspace.Settings.GradingScale = scale;
        _state.Save();
    }

    [RelayCommand]
    private void SetDecimalPlaces(DecimalPlacesMode mode)
    {
        _state.Workspace.Settings.DecimalPlaces = mode;
        _state.Save();
    }

    [RelayCommand]
    private void ToggleRoundSubjectAverage()
    {
        _state.Workspace.Settings.RoundSubjectAverage = !_state.Workspace.Settings.RoundSubjectAverage;
        _state.Save();
    }

    [RelayCommand]
    private void SetTheme(AppThemeMode mode)
    {
        _state.Workspace.Settings.Theme = mode;
        _state.ApplyTheme(mode);
        _state.Save();
    }

    [RelayCommand]
    private void SetSubjectIndicator(SubjectIndicatorMode mode)
    {
        _state.Workspace.Settings.SubjectIndicator = mode;
        _state.Save();
    }

    [RelayCommand]
    private void SetLanguage(AppLanguage lang)
    {
        _state.Workspace.Settings.Language = lang;
        _state.Localization.CurrentLanguage = lang;
        _state.Save();
    }

    [RelayCommand]
    private void ApplyDeadline()
    {
        if (string.IsNullOrWhiteSpace(DeadlineText))
        {
            _state.Workspace.Settings.GoalDeadline = null;
            _state.Save();
            return;
        }

        if (DateTime.TryParse(DeadlineText.Trim(), out var parsed))
        {
            _state.Workspace.Settings.GoalDeadline = parsed.Date;
            _state.Save();
        }
    }
}