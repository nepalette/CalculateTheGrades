using System.Globalization;
using StudyProgress.Core.Models;

namespace StudyProgress.Core.Services;

public enum GradeColorTier
{
    None,
    VeryLow,   // красный (низкие баллы)
    Low,       // оранжево-красный
    MediumLow, // жёлто-оранжевый
    Medium,    // жёлтый / салатовый
    Good,      // светло-зелёный
    High       // насыщенный зелёный (цель / высокие баллы)
}

public sealed class GradeCalculatorService
{
    public double? CalculateSubjectAverage(SubjectItem subject, UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(settings);

        if (subject.Grades.Count == 0)
            return null;

        double average = subject.Grades.Average(g => g.Value);

        if (settings.RoundSubjectAverage)
            average = Math.Round(average, MidpointRounding.AwayFromZero);

        return RoundToScaleDecimals(average, settings.DecimalPlaces);
    }

    public double? CalculateOverallAverage(IEnumerable<SubjectItem> subjects, UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(subjects);
        ArgumentNullException.ThrowIfNull(settings);

        var averages = subjects
            .Select(s => CalculateSubjectAverage(s, settings))
            .Where(avg => avg.HasValue)
            .Select(avg => avg!.Value)
            .ToList();

        if (averages.Count == 0)
            return null;

        return RoundToScaleDecimals(averages.Average(), settings.DecimalPlaces);
    }

    public double? CalculateDeltaFromTarget(double? currentAverage, double? targetGrade, DecimalPlacesMode decimals)
    {
        if (!currentAverage.HasValue || !targetGrade.HasValue)
            return null;

        return RoundToScaleDecimals(currentAverage.Value - targetGrade.Value, decimals);
    }

    public string FormatGrade(double? value, DecimalPlacesMode decimals, string emptyPlaceholder = "—")
    {
        if (!value.HasValue)
            return emptyPlaceholder;

        int digits = (int)decimals;
        string format = digits == 0 ? "0" : "0." + new string('0', digits);
        return value.Value.ToString(format, new CultureInfo("ru-RU"));
    }

    public string FormatDelta(double? delta, DecimalPlacesMode decimals, string emptyPlaceholder = "—")
    {
        if (!delta.HasValue)
            return emptyPlaceholder;

        int digits = (int)decimals;
        string format = digits == 0 ? "+0;-0;0" : "+0." + new string('0', digits) + ";-0." + new string('0', digits) + ";0";
        return delta.Value.ToString(format, new CultureInfo("ru-RU"));
    }

    public GradeColorTier GetColorTier(double? grade, GradingScale scale)
    {
        if (!grade.HasValue)
            return GradeColorTier.None;

        double maxScale = (double)scale;
        double ratio = Math.Clamp(grade.Value / maxScale, 0.0, 1.0);

        return ratio switch
        {
            < 0.25 => GradeColorTier.VeryLow,
            < 0.45 => GradeColorTier.Low,
            < 0.65 => GradeColorTier.MediumLow,
            < 0.80 => GradeColorTier.Medium,
            < 0.90 => GradeColorTier.Good,
            _ => GradeColorTier.High
        };
    }

    private static double RoundToScaleDecimals(double value, DecimalPlacesMode decimals) =>
        Math.Round(value, (int)decimals, MidpointRounding.AwayFromZero);
}