using StudyProgress.Core.Models;
using StudyProgress.Core.Services;
using Xunit;

namespace StudyProgress.Tests;

public sealed class StudyProgressCoreTests
{
    private readonly GradeCalculatorService _calculator = new();
    private readonly InputValidationService _validator = new();

    [Fact]
    public void CalculateSubjectAverage_AndDelta_RespectsDecimalPlaces()
    {
        var settings = new UserSettings
        {
            GradingScale = GradingScale.TenPoint,
            DecimalPlaces = DecimalPlacesMode.One,
            RoundSubjectAverage = false
        };

        var subject = new SubjectItem
        {
            Name = "Компьютерные системы и сети",
            TargetGrade = 10,
            Grades =
            [
                new GradeEntry { Value = 9, Label = "Лаб 1" },
                new GradeEntry { Value = 10, Label = "Лаб 2" }
            ]
        };

        double? average = _calculator.CalculateSubjectAverage(subject, settings);
        double? delta = _calculator.CalculateDeltaFromTarget(average, subject.TargetGrade, settings.DecimalPlaces);

        Assert.Equal(9.5, average);
        Assert.Equal(-0.5, delta);
        Assert.Equal("9,5", _calculator.FormatGrade(average, settings.DecimalPlaces));
        Assert.Equal("-0,5", _calculator.FormatDelta(delta, settings.DecimalPlaces));
    }

    [Theory]
    [InlineData("9,5", GradingScale.TenPoint, true, 9.5)]
    [InlineData("8.25", GradingScale.TenPoint, true, 8.25)]
    [InlineData("11", GradingScale.TenPoint, false, 0)]
    [InlineData("abc", GradingScale.TenPoint, false, 0)]
    public void TryParseGrade_ValidatesRangeAndSeparators(
        string rawInput,
        GradingScale scale,
        bool expectedSuccess,
        double expectedValue)
    {
        bool actualSuccess = _validator.TryParseGrade(rawInput, scale, out double actualValue);

        Assert.Equal(expectedSuccess, actualSuccess);
        if (expectedSuccess)
        {
            Assert.Equal(expectedValue, actualValue);
        }
    }

    [Fact]
    public void SerializeAndDeserializeJson_PreservesWorkspaceState()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "StudyProgressTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            var logger = new AppLoggerService(Path.Combine(tempDir, "app.log"));
            var serializer = new StudyDataSerializerService(logger);
            var manager = new StudyManagerService(_calculator, _validator, logger);

            var subject = manager.CreateSubject("Аналитическая геометрия", "Белова С. В.", 9);
            manager.AddGrade(subject, 8, "Контрольная 1");

            var workspace = new StudyWorkspaceData
            {
                ActiveSubjects = [subject],
                Settings = new UserSettings { DecimalPlaces = DecimalPlacesMode.Two }
            };

            string jsonPath = Path.Combine(tempDir, "workspace.json");
            serializer.SaveJsonToFile(jsonPath, workspace);
            StudyWorkspaceData loaded = serializer.LoadJsonFromFile(jsonPath);

            Assert.Single(loaded.ActiveSubjects);
            Assert.Equal("Аналитическая геометрия", loaded.ActiveSubjects[0].Name);
            Assert.Equal(DecimalPlacesMode.Two, loaded.Settings.DecimalPlaces);
            Assert.True(File.Exists(logger.LogFilePath));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ArchiveSemester_AndDeleteSelected_UpdatesArchiveCollection()
    {
        var manager = new StudyManagerService(_calculator, _validator);
        var settings = new UserSettings { DecimalPlaces = DecimalPlacesMode.One };

        var subject = manager.CreateSubject("Математический анализ", targetGrade: 9);
        manager.AddGrade(subject, 8);
        manager.AddGrade(subject, 9);

        var sem1 = manager.ArchiveCurrentSemester("Семестр 1 23/24", [subject], settings, semesterTarget: 10);
        var sem2 = manager.ArchiveCurrentSemester("Семестр 2 23/24", [subject], settings, semesterTarget: 8);

        var archiveList = new List<ArchivedSemester> { sem1, sem2 };
        int removed = manager.RemoveArchivedSemesters(archiveList, [sem1.Id]);

        Assert.Equal(1, removed);
        Assert.Single(archiveList);
        Assert.Equal("Семестр 2 23/24", archiveList[0].Title);
        Assert.Equal(8.5, sem1.AverageGrade);
        Assert.Equal(-1.5, sem1.DeltaFromTarget);
    }
}