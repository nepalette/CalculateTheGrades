namespace StudyProgress.Core.Models;

public sealed class GradeEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public double Value { get; set; }
    public string Label { get; set; } = string.Empty;
    public DateTime Date { get; set; } = DateTime.Today;
}

public sealed class SubjectItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Teacher { get; set; }
    public double? TargetGrade { get; set; }
    public List<GradeEntry> Grades { get; set; } = [];
}

public sealed class ArchivedSemester
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public DateTime ArchivedDate { get; set; } = DateTime.Today;
    public double? AverageGrade { get; set; }
    public double? TargetGrade { get; set; }
    public double? DeltaFromTarget { get; set; }
    public int SubjectsCount { get; set; }
    public List<SubjectItem> Subjects { get; set; } = [];
}

public sealed class UserSettings
{
    public GradingScale GradingScale { get; set; } = GradingScale.TenPoint;
    public DecimalPlacesMode DecimalPlaces { get; set; } = DecimalPlacesMode.One;
    public bool RoundSubjectAverage { get; set; }
    public AppThemeMode Theme { get; set; } = AppThemeMode.System;
    public SubjectIndicatorMode SubjectIndicator { get; set; } = SubjectIndicatorMode.AverageGrade;
    public AppLanguage Language { get; set; } = AppLanguage.Russian;
    public DateTime? GoalDeadline { get; set; }
}