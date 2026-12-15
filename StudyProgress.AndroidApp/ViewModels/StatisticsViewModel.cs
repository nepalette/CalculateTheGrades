using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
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
    private string _semesterTitle = "Семестр 1 23/24";

    [ObservableProperty]
    private string _averageScoreText = "—";

    [ObservableProperty]
    private bool _hasAverageScore;

    [ObservableProperty]
    private GradeColorTier _overallTier = GradeColorTier.None;

    [ObservableProperty]
    private string _targetScoreText = "—";

    [ObservableProperty]
    private bool _hasTargetScore;

    [ObservableProperty]
    private string _resultScoreText = "—";

    [ObservableProperty]
    private bool _hasResultScore;

    [ObservableProperty]
    private GradeColorTier _resultTier = GradeColorTier.None;

    [ObservableProperty]
    private string _daysCountText = "—";

    [ObservableProperty]
    private bool _hasDaysCount;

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
        int decimals = Math.Clamp((int)settings.DecimalPlaces, 0, 2);
        bool roundingEnabled = IsRoundingEnabled(settings);

        SemesterTitle = TryGetStringProp(_state.Workspace, "SemesterTitle", "CurrentSemesterName", "SemesterName")
                        ?? TryGetStringProp(_state, "SemesterTitle", "CurrentSemesterName")
                        ?? (_state.Workspace.ArchivedSemesters.Count > 0
                            ? $"Текущий семестр · Архив: {_state.Workspace.ArchivedSemesters.Count}"
                            : "Семестр 1 23/24");

        double? avg = TryCalculateOverallAverage(active, settings);
        OverallAverageNumeric = avg;
        if (avg.HasValue)
        {
            AverageScoreText = FormatScore(avg.Value, decimals, roundingEnabled, culture, signed: false);
            HasAverageScore = true;
            OverallTier = _state.Calculator.GetColorTier(avg.Value, settings.GradingScale);
        }
        else
        {
            AverageScoreText = "—";
            HasAverageScore = false;
            OverallTier = GradeColorTier.None;
        }

        double? goal = ResolveEffectiveGoal(active);
        if (goal.HasValue)
        {
            TargetScoreText = FormatScore(goal.Value, decimals, roundingEnabled, culture, signed: false);
            HasTargetScore = true;
        }
        else
        {
            TargetScoreText = "—";
            HasTargetScore = false;
        }

        if (avg.HasValue && goal.HasValue)
        {
            double delta = avg.Value - goal.Value;
            ResultScoreText = FormatScore(delta, decimals, roundingEnabled, culture, signed: true);
            HasResultScore = true;
            ResultTier = delta >= 0 ? GradeColorTier.High : GradeColorTier.VeryLow;
        }
        else
        {
            ResultScoreText = "—";
            HasResultScore = false;
            ResultTier = GradeColorTier.None;
        }

        int? daysRemaining = ResolveRemainingDays();
        if (daysRemaining.HasValue)
        {
            DaysCountText = Math.Max(0, daysRemaining.Value).ToString(CultureInfo.InvariantCulture);
            HasDaysCount = true;
        }
        else
        {
            DaysCountText = "—";
            HasDaysCount = false;
        }

        SubjectRows.Clear();
        ProgressSeries.Clear();

        var orderedGrades = active
            .SelectMany(s => s.Grades.Select(g => new { Subject = s, Grade = g }))
            .OrderBy(x => x.Grade.Date)
            .ToList();

        foreach (var entry in orderedGrades)
        {
            ProgressSeries.Add(new TrendPoint(
                entry.Grade.Date.ToString("dd.MM"),
                entry.Grade.Value));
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
                    ? FormatScore(subjAvg.Value, decimals, roundingEnabled, culture, signed: false)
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
            BestSubjectGradeText = FormatScore(best.Average, decimals, roundingEnabled, culture, signed: false);
            BestSubjectTier = _state.Calculator.GetColorTier(best.Average, settings.GradingScale);

            WorstSubjectText = worst.Subject.Name;
            WorstSubjectGradeText = FormatScore(worst.Average, decimals, roundingEnabled, culture, signed: false);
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

    private double? TryCalculateOverallAverage(IEnumerable<SubjectItem> active, object settings)
    {
        double? avg = _state.Calculator.CalculateOverallAverage(active, (dynamic)settings);
        if (avg.HasValue && !double.IsNaN(avg.Value) && !double.IsInfinity(avg.Value))
            return avg.Value;

        var subjAvgs = new List<double>();
        foreach (var subj in active)
        {
            double? sAvg = _state.Calculator.CalculateSubjectAverage(subj, (dynamic)settings);
            if (sAvg.HasValue && !double.IsNaN(sAvg.Value) && !double.IsInfinity(sAvg.Value))
                subjAvgs.Add(sAvg.Value);
        }

        return subjAvgs.Count > 0 ? subjAvgs.Average() : null;
    }

    private double? ResolveEffectiveGoal(IEnumerable<SubjectItem> activeSubjects)
    {
        if (_state.OverallGoal.HasValue)
            return _state.OverallGoal.Value;

        var directGoal = TryGetDoubleProp(_state, "OverallGoal", "Goal", "TargetGrade", "TargetScore", "SemesterGoal")
                         ?? TryGetDoubleProp(_state.Workspace, "OverallGoal", "Goal", "TargetGrade", "TargetScore", "SemesterGoal");
        if (directGoal.HasValue)
            return directGoal.Value;

        var subjectTargets = activeSubjects
            .Where(s => s.TargetGrade.HasValue)
            .Select(s => s.TargetGrade!.Value)
            .ToList();

        return subjectTargets.Count > 0 ? subjectTargets.Average() : null;
    }

    private int? ResolveRemainingDays()
    {
        if (_state.RemainingDays.HasValue)
            return _state.RemainingDays.Value;

        object?[] sources = [_state, _state.Workspace, _state.Workspace.Settings];
        foreach (var src in sources)
        {
            if (src is null)
                continue;

            foreach (var name in new[] { "RemainingDays", "DaysRemaining", "DaysLeft" })
            {
                var prop = src.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
                var raw = prop?.GetValue(src);
                if (raw is int i)
                    return i;
            }

            foreach (var datePropName in new[] { "Deadline", "EndDate", "SemesterEndDate", "TargetDate", "DueDate" })
            {
                var prop = src.GetType().GetProperty(datePropName, BindingFlags.Instance | BindingFlags.Public);
                var raw = prop?.GetValue(src);
                if (raw is DateTime dt && dt != default)
                    return (dt.Date - DateTime.Today).Days;
                if (raw is DateTimeOffset dto && dto != default)
                    return (dto.Date - DateTime.Today).Days;
            }
        }

        return null;
    }

    private static bool IsRoundingEnabled(object settings)
    {
        foreach (var name in new[] { "RoundSubjectAverage", "RoundGrades", "IsRoundingEnabled" })
        {
            var prop = settings.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            if (prop?.GetValue(settings) is bool b)
                return b;
        }
        return true;
    }

    private static string FormatScore(
        double value,
        int decimals,
        bool roundingEnabled,
        CultureInfo culture,
        bool signed)
    {
        string formatted = roundingEnabled
            ? Math.Round(value, decimals, MidpointRounding.AwayFromZero).ToString($"F{decimals}", culture)
            : value.ToString("0.################", culture);

        if (signed && value > 0 && !formatted.StartsWith('+'))
            formatted = "+" + formatted;

        return formatted;
    }

    private static string? TryGetStringProp(object? obj, params string[] propNames)
    {
        if (obj is null)
            return null;

        foreach (var name in propNames)
        {
            var val = obj.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public)?.GetValue(obj)?.ToString();
            if (!string.IsNullOrWhiteSpace(val))
                return val;
        }

        return null;
    }

    private static double? TryGetDoubleProp(object? obj, params string[] propNames)
    {
        if (obj is null)
            return null;

        foreach (var name in propNames)
        {
            var raw = obj.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public)?.GetValue(obj);
            if (raw is null)
                continue;
            if (raw is double d && !double.IsNaN(d) && !double.IsInfinity(d))
                return d;
            if (raw is float f && !float.IsNaN(f) && !float.IsInfinity(f))
                return f;
            if (raw is decimal dec)
                return (double)dec;
            if (raw is int i)
                return i;
        }

        return null;
    }
}