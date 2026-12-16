using System.Globalization;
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
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

        try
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
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public void CalculateSubjectAverage_WithGradesAndWorks_ComputesExpectedAverage()
    {
        var settings = new UserSettings
        {
            GradingScale = GradingScale.TenPoint,
            DecimalPlaces = DecimalPlacesMode.One,
            RoundSubjectAverage = false
        };

        // Проверяются оценки и учебные работы (контрольные/лабораторные), представленные в коллекции оценок предмета.
        // Если в вашей модели SubjectItem работы хранятся в отдельном свойстве (например, Works/Assignments),
        // скорректируйте инициализацию свойств объекта SubjectItem под сигнатуру GradeCalculatorService.
        var subject = new SubjectItem
        {
            Name = "Базы данных",
            TargetGrade = 9,
            Grades =
            [
                new GradeEntry { Value = 8, Label = "Текущий опрос" },
                new GradeEntry { Value = 10, Label = "Контрольная работа" },
                new GradeEntry { Value = 7, Label = "Курсовая работа" }
            ]
        };

        double? average = _calculator.CalculateSubjectAverage(subject, settings);

        Assert.NotNull(average);
        Assert.InRange(average.Value, 8.2, 8.4);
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
}