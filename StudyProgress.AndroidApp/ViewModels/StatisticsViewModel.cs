using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.ViewModels;

public sealed partial class SubjectStatRow : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private double _averageValue;

    [ObservableProperty]
    private string _averageText = "—";

    [ObservableProperty]
    private GradeColorTier _tier = GradeColorTier.None;

    [ObservableProperty]
    private int _gradesCount;
}

public sealed record TrendPoint(string Label, double Value);

public sealed partial class StatisticsViewModel : ObservableObject
{
    private readonly AppStateService _state;

    public StatisticsViewModel(AppStateService state)
    {
        _state = state;
        _state.StateChanged += Refresh;
        _state.Localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Localization));
        Refresh();
    }

    public LocalizationService Localization => _state.Localization;

    public ObservableCollection<SubjectStatRow> SubjectRows { get; } = [];

    public List<TrendPoint> ProgressSeries { get; } = [];

    public double MaxScaleValue => (double)_state.Workspace.Settings.GradingScale;

    public double? OverallAverageNumeric { get; private set; }

    [ObservableProperty]
    private string _semesterSubtitle = "Семестр";

    [ObservableProperty]
    private string _overallAverageText = "—";

    [ObservableProperty]
    private GradeColorTier _overallTier = GradeColorTier.None;

    [ObservableProperty]
    private string _goalText = "—";

    [ObservableProperty]
    private string _resultDeltaText = "—";

    [ObservableProperty]
    private GradeColorTier _resultTier = GradeColorTier.None;

    [ObservableProperty]
    private string _daysText = "—";

    [ObservableProperty]
    private string _bestSubjectText = "—";

    [ObservableProperty]
    private string _bestSubjectGradeText = string.Empty;

    [ObservableProperty]
    private GradeColorTier _bestSubjectTier = GradeColorTier.None;

    [ObservableProperty]
    private string _worstSubjectText = "—";

    [ObservableProperty]
    private string _worstSubjectGradeText = string.Empty;

    [ObservableProperty]
    private GradeColorTier _worstSubjectTier = GradeColorTier.None;

    [ObservableProperty]
    private int _totalSubjectsCount;

    [ObservableProperty]
    private int _totalGradesCount;

    public void Refresh()
    {
        var settings = _state.Workspace.Settings;
        var active = _state.Workspace.ActiveSubjects;
        var culture = new CultureInfo("ru-RU");

        SemesterSubtitle = _state.Workspace.ArchivedSemesters.Count > 0
            ? $"Активный семестр · Архив: {_state.Workspace.ArchivedSemesters.Count}"
            : "Текущий семестр";

        double? avg = _state.Calculator.CalculateOverallAverage(active, settings);
        OverallAverageNumeric = avg;
        OverallAverageText = avg.HasValue
            ? avg.Value.ToString($"F{(int)settings.DecimalPlaces}", culture)
            : "—";
        OverallTier = _state.Calculator.GetColorTier(avg, settings.GradingScale);

        GoalText = _state.OverallGoal.HasValue
            ? _state.OverallGoal.Value.ToString($"F{(int)settings.DecimalPlaces}", culture)
            : "—";

        double? delta = _state.Calculator.CalculateDeltaFromTarget(avg, _state.OverallGoal, settings.DecimalPlaces);
        if (delta.HasValue)
        {
            string sign = delta.Value > 0 ? "+" : string.Empty;
            ResultDeltaText = $"{sign}{delta.Value.ToString($"F{(int)settings.DecimalPlaces}", culture)}";
            ResultTier = delta.Value >= 0 ? GradeColorTier.High : GradeColorTier.VeryLow;
        }
        else
        {
            ResultDeltaText = "—";
            ResultTier = GradeColorTier.None;
        }

        DaysText = _state.RemainingDays.HasValue
            ? Math.Max(0, _state.RemainingDays.Value).ToString(CultureInfo.InvariantCulture)
            : "—";

        SubjectRows.Clear();
        ProgressSeries.Clear();

        var orderedGrades = active
            .SelectMany(s => s.Grades.Select(g => new { Subject = s, Grade = g }))
            .OrderBy(x => x.Grade.Date)
            .ToList();

        int idx = 1;
        foreach (var entry in orderedGrades)
        {
            ProgressSeries.Add(new TrendPoint(
                entry.Grade.Date.ToString("dd.MM"),
                entry.Grade.Value));
            idx++;
        }

        var scoredSubjects = new List<(SubjectItem Subject, double Average, int Count)>();

        foreach (var subj in active)
        {
            double? subjAvg = _state.Calculator.CalculateSubjectAverage(subj, settings);
            int count = subj.Grades.Count;

            if (subjAvg.HasValue)
            {
                scoredSubjects.Add((subj, subjAvg.Value, count));
            }

            SubjectRows.Add(new SubjectStatRow
            {
                Name = subj.Name,
                AverageValue = subjAvg ?? 0,
                AverageText = subjAvg.HasValue
                    ? subjAvg.Value.ToString($"F{(int)settings.DecimalPlaces}", culture)
                    : "—",
                Tier = _state.Calculator.GetColorTier(subjAvg, settings.GradingScale),
                GradesCount = count
            });
        }

        TotalSubjectsCount = active.Count;
        TotalGradesCount = orderedGrades.Count;

        if (scoredSubjects.Count > 0)
        {
            var best = scoredSubjects.OrderByDescending(x => x.Average).First();
            var worst = scoredSubjects.OrderBy(x => x.Average).First();

            BestSubjectText = best.Subject.Name;
            BestSubjectGradeText = best.Average.ToString($"F{(int)settings.DecimalPlaces}", culture);
            BestSubjectTier = _state.Calculator.GetColorTier(best.Average, settings.GradingScale);

            WorstSubjectText = worst.Subject.Name;
            WorstSubjectGradeText = worst.Average.ToString($"F{(int)settings.DecimalPlaces}", culture);
            WorstSubjectTier = _state.Calculator.GetColorTier(worst.Average, settings.GradingScale);
        }
        else
        {
            BestSubjectText = "—";
            BestSubjectGradeText = string.Empty;
            BestSubjectTier = GradeColorTier.None;

            WorstSubjectText = "—";
            WorstSubjectGradeText = string.Empty;
            WorstSubjectTier = GradeColorTier.None;
        }

        OnPropertyChanged(nameof(MaxScaleValue));
    }
}