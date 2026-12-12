using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.ViewModels;

public sealed partial class AssistantHintItem : ObservableObject
{
    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _body = string.Empty;

    [ObservableProperty]
    private GradeColorTier _tier = GradeColorTier.None;
}

public sealed partial class AssistantViewModel : ObservableObject
{
    private readonly AppStateService _state;

    public AssistantViewModel(AppStateService state)
    {
        _state = state;
        _state.StateChanged += Refresh;
        _state.Localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Localization));
        Refresh();
    }

    public LocalizationService Localization => _state.Localization;

    public ObservableCollection<AssistantHintItem> Hints { get; } = [];

    [ObservableProperty]
    private string _summaryHeadline = string.Empty;

    [ObservableProperty]
    private GradeColorTier _summaryTier = GradeColorTier.None;

    [ObservableProperty]
    private string _promptInput = string.Empty;

    [ObservableProperty]
    private string _answerText = string.Empty;

    public void Refresh()
    {
        var settings = _state.Workspace.Settings;
        var active = _state.Workspace.ActiveSubjects;

        double? overallAvg = _state.Calculator.CalculateOverallAverage(active, settings);
        string avgFormatted = _state.Calculator.FormatGrade(overallAvg, settings.DecimalPlaces);
        SummaryTier = _state.Calculator.GetColorTier(overallAvg, settings.GradingScale);

        double? goal = _state.OverallGoal;
        double? delta = _state.Calculator.CalculateDeltaFromTarget(overallAvg, goal, settings.DecimalPlaces);
        string deltaFormatted = _state.Calculator.FormatDelta(delta, settings.DecimalPlaces);

        SummaryHeadline = goal.HasValue
            ? $"Avg: {avgFormatted}  |  Goal: {_state.Calculator.FormatGrade(goal, settings.DecimalPlaces)} ({deltaFormatted})"
            : $"Avg: {avgFormatted}";

        Hints.Clear();

        if (_state.RemainingDays.HasValue)
        {
            Hints.Add(new AssistantHintItem
            {
                Title = "Deadline",
                Body = $"{_state.RemainingDays.Value} days remaining until target date.",
                Tier = _state.RemainingDays.Value > 7 ? GradeColorTier.Good : GradeColorTier.MediumLow
            });
        }

        var belowTarget = active
            .Where(s => s.TargetGrade.HasValue)
            .Select(s => new
            {
                Subject = s,
                Avg = _state.Calculator.CalculateSubjectAverage(s, settings)
            })
            .Where(x => x.Avg.HasValue && x.Avg!.Value < x.Subject.TargetGrade!.Value)
            .OrderBy(x => x.Avg!.Value - x.Subject.TargetGrade!.Value)
            .ToList();

        if (belowTarget.Count > 0)
        {
            var focus = belowTarget.First();
            Hints.Add(new AssistantHintItem
            {
                Title = focus.Subject.Name,
                Body = $"Current {_state.Calculator.FormatGrade(focus.Avg, settings.DecimalPlaces)} vs target {_state.Calculator.FormatGrade(focus.Subject.TargetGrade, settings.DecimalPlaces)}. Focus on adding high grades here.",
                Tier = GradeColorTier.Low
            });
        }
        else if (active.Count > 0)
        {
            Hints.Add(new AssistantHintItem
            {
                Title = "On track",
                Body = "Active subjects with targets are meeting or exceeding their goals.",
                Tier = GradeColorTier.High
            });
        }
    }

    [RelayCommand]
    private void AskQuickTip(string? topic)
    {
        var settings = _state.Workspace.Settings;
        var active = _state.Workspace.ActiveSubjects;
        double? overallAvg = _state.Calculator.CalculateOverallAverage(active, settings);
        string avgText = _state.Calculator.FormatGrade(overallAvg, settings.DecimalPlaces);

        if (string.Equals(topic, "goal", StringComparison.OrdinalIgnoreCase))
        {
            if (!_state.OverallGoal.HasValue)
            {
                AnswerText = $"Current average is {avgText}. Set an overall goal on the dashboard to track your delta.";
                return;
            }

            double? delta = _state.Calculator.CalculateDeltaFromTarget(overallAvg, _state.OverallGoal, settings.DecimalPlaces);
            AnswerText = delta.HasValue
                ? $"Current average: {avgText}. Goal: {_state.Calculator.FormatGrade(_state.OverallGoal, settings.DecimalPlaces)}. Delta: {_state.Calculator.FormatDelta(delta, settings.DecimalPlaces)}."
                : $"Current average: {avgText}. Add grades to calculate delta.";
            return;
        }

        if (string.Equals(topic, "lowest", StringComparison.OrdinalIgnoreCase))
        {
            var lowest = active
                .Select(s => new { Subject = s, Avg = _state.Calculator.CalculateSubjectAverage(s, settings) })
                .Where(x => x.Avg.HasValue)
                .OrderBy(x => x.Avg!.Value)
                .FirstOrDefault();

            AnswerText = lowest is not null
                ? $"Lowest subject: {lowest.Subject.Name} ({_state.Calculator.FormatGrade(lowest.Avg, settings.DecimalPlaces)})."
                : "No rated subjects yet.";
            return;
        }

        if (!string.IsNullOrWhiteSpace(PromptInput))
        {
            AnswerText = $"[{PromptInput.Trim()}] — Current average: {avgText} across {active.Count} active subjects.";
            PromptInput = string.Empty;
        }
    }
}