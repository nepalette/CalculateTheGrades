using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.ViewModels;

public sealed partial class SubjectStatRow : ObservableObject
{
    public required SubjectItem Subject { get; init; }

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _averageText = "—";

    [ObservableProperty]
    private GradeColorTier _tier = GradeColorTier.None;

    [ObservableProperty]
    private int _gradesCount;
}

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

    public ObservableCollection<SubjectStatRow> Items { get; } = [];

    [ObservableProperty]
    private string _overallAverageText = "—";

    [ObservableProperty]
    private GradeColorTier _overallTier = GradeColorTier.None;

    [ObservableProperty]
    private string _bestSubjectText = "—";

    [ObservableProperty]
    private string _bestSubjectGradeText = "—";

    [ObservableProperty]
    private GradeColorTier _bestSubjectTier = GradeColorTier.None;

    [ObservableProperty]
    private string _worstSubjectText = "—";

    [ObservableProperty]
    private string _worstSubjectGradeText = "—";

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

        TotalSubjectsCount = active.Count;
        TotalGradesCount = active.Sum(s => s.Grades.Count);

        double? overallAvg = _state.Calculator.CalculateOverallAverage(active, settings);
        OverallAverageText = _state.Calculator.FormatGrade(overallAvg, settings.DecimalPlaces);
        OverallTier = _state.Calculator.GetColorTier(overallAvg, settings.GradingScale);

        var rated = active
            .Select(s => new
            {
                Subject = s,
                Avg = _state.Calculator.CalculateSubjectAverage(s, settings)
            })
            .Where(x => x.Avg.HasValue)
            .OrderByDescending(x => x.Avg!.Value)
            .ToList();

        if (rated.Count > 0)
        {
            var best = rated.First();
            BestSubjectText = best.Subject.Name;
            BestSubjectGradeText = _state.Calculator.FormatGrade(best.Avg, settings.DecimalPlaces);
            BestSubjectTier = _state.Calculator.GetColorTier(best.Avg, settings.GradingScale);

            var worst = rated.Last();
            WorstSubjectText = worst.Subject.Name;
            WorstSubjectGradeText = _state.Calculator.FormatGrade(worst.Avg, settings.DecimalPlaces);
            WorstSubjectTier = _state.Calculator.GetColorTier(worst.Avg, settings.GradingScale);
        }
        else
        {
            BestSubjectText = "—";
            BestSubjectGradeText = "—";
            BestSubjectTier = GradeColorTier.None;

            WorstSubjectText = "—";
            WorstSubjectGradeText = "—";
            WorstSubjectTier = GradeColorTier.None;
        }

        Items.Clear();
        foreach (var item in rated)
        {
            Items.Add(new SubjectStatRow
            {
                Subject = item.Subject,
                Name = item.Subject.Name,
                AverageText = _state.Calculator.FormatGrade(item.Avg, settings.DecimalPlaces),
                Tier = _state.Calculator.GetColorTier(item.Avg, settings.GradingScale),
                GradesCount = item.Subject.Grades.Count
            });
        }

        foreach (var unrated in active.Where(s => !_state.Calculator.CalculateSubjectAverage(s, settings).HasValue))
        {
            Items.Add(new SubjectStatRow
            {
                Subject = unrated,
                Name = unrated.Name,
                AverageText = _state.Calculator.FormatGrade(null, settings.DecimalPlaces),
                Tier = GradeColorTier.None,
                GradesCount = unrated.Grades.Count
            });
        }
    }
}