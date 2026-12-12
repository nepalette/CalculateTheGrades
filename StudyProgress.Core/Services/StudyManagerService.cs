using StudyProgress.Core.Models;

namespace StudyProgress.Core.Services;

public sealed class StudyManagerService
{
    private readonly GradeCalculatorService _calculator;
    private readonly InputValidationService _validator;
    private readonly AppLoggerService? _logger;

    public StudyManagerService(
        GradeCalculatorService calculator,
        InputValidationService validator,
        AppLoggerService? logger = null)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _logger = logger;
    }

    public SubjectItem CreateSubject(string name, string? teacher = null, double? targetGrade = null)
    {
        if (!_validator.IsValidSubjectName(name))
            throw new ArgumentException("Invalid subject name.", nameof(name));

        if (!_validator.IsValidTeacherName(teacher))
            throw new ArgumentException("Invalid teacher name.", nameof(teacher));

        string cleanName = _validator.NormalizeLabel(name);
        string? cleanTeacher = string.IsNullOrWhiteSpace(teacher) ? null : _validator.NormalizeLabel(teacher);

        var subject = new SubjectItem
        {
            Name = cleanName,
            Teacher = cleanTeacher,
            TargetGrade = targetGrade
        };

        _logger?.Info($"Created subject '{subject.Name}' (Target: {targetGrade?.ToString() ?? "none"})");
        return subject;
    }

    public GradeEntry AddGrade(SubjectItem subject, double value, string? label = null, DateTime? date = null)
    {
        ArgumentNullException.ThrowIfNull(subject);

        var entry = new GradeEntry
        {
            Value = value,
            Label = _validator.NormalizeLabel(label),
            Date = (date ?? DateTime.Today).Date
        };

        subject.Grades.Add(entry);
        _logger?.Info($"Added grade {value} to subject '{subject.Name}'");
        return entry;
    }

    public ArchivedSemester ArchiveCurrentSemester(
        string title,
        IEnumerable<SubjectItem> activeSubjects,
        UserSettings settings,
        double? semesterTarget = null,
        DateTime? archivedDate = null)
    {
        ArgumentNullException.ThrowIfNull(activeSubjects);
        ArgumentNullException.ThrowIfNull(settings);

        if (!_validator.IsValidSemesterTitle(title))
            throw new ArgumentException("Invalid semester title.", nameof(title));

        var clonedSubjects = activeSubjects
            .Select(s => new SubjectItem
            {
                Id = s.Id,
                Name = s.Name,
                Teacher = s.Teacher,
                TargetGrade = s.TargetGrade,
                Grades = s.Grades
                    .Select(g => new GradeEntry
                    {
                        Id = g.Id,
                        Value = g.Value,
                        Label = g.Label,
                        Date = g.Date
                    })
                    .ToList()
            })
            .ToList();

        double? average = _calculator.CalculateOverallAverage(clonedSubjects, settings);
        double? effectiveTarget = semesterTarget ?? CalculateFallbackTarget(clonedSubjects, settings.DecimalPlaces);
        double? delta = _calculator.CalculateDeltaFromTarget(average, effectiveTarget, settings.DecimalPlaces);

        var archive = new ArchivedSemester
        {
            Title = _validator.NormalizeLabel(title),
            ArchivedDate = (archivedDate ?? DateTime.Today).Date,
            AverageGrade = average,
            TargetGrade = effectiveTarget,
            DeltaFromTarget = delta,
            SubjectsCount = clonedSubjects.Count,
            Subjects = clonedSubjects
        };

        _logger?.Info($"Archived semester '{archive.Title}' with {archive.SubjectsCount} subjects");
        return archive;
    }

    public int RemoveArchivedSemesters(IList<ArchivedSemester> archiveList, IEnumerable<Guid> semesterIdsToDelete)
    {
        ArgumentNullException.ThrowIfNull(archiveList);
        ArgumentNullException.ThrowIfNull(semesterIdsToDelete);

        var idSet = semesterIdsToDelete.ToHashSet();
        int removed = 0;

        for (int i = archiveList.Count - 1; i >= 0; i--)
        {
            if (idSet.Contains(archiveList[i].Id))
            {
                archiveList.RemoveAt(i);
                removed++;
            }
        }

        _logger?.Info($"Removed {removed} archived semester(s)");
        return removed;
    }

    public List<SubjectItem> RestoreSubjectsFromArchive(ArchivedSemester semester)
    {
        ArgumentNullException.ThrowIfNull(semester);

        var restored = semester.Subjects
            .Select(s => new SubjectItem
            {
                Id = Guid.NewGuid(),
                Name = s.Name,
                Teacher = s.Teacher,
                TargetGrade = s.TargetGrade,
                Grades = s.Grades
                    .Select(g => new GradeEntry
                    {
                        Id = Guid.NewGuid(),
                        Value = g.Value,
                        Label = g.Label,
                        Date = g.Date
                    })
                    .ToList()
            })
            .ToList();

        _logger?.Info($"Restored {restored.Count} subject(s) from archive '{semester.Title}'");
        return restored;
    }

    private static double? CalculateFallbackTarget(List<SubjectItem> subjects, DecimalPlacesMode decimals)
    {
        var targets = subjects
            .Where(s => s.TargetGrade.HasValue)
            .Select(s => s.TargetGrade!.Value)
            .ToList();

        if (targets.Count == 0)
            return null;

        return Math.Round(targets.Average(), (int)decimals, MidpointRounding.AwayFromZero);
    }
}