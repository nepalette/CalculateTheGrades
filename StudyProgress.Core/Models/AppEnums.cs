namespace StudyProgress.Core.Models;

public enum GradingScale
{
    FivePoint = 5,     // 1..5
    TenPoint = 10,     // 1..10
    TwelvePoint = 12   // 1..12
}

public enum DecimalPlacesMode
{
    Zero = 0,
    One = 1,
    Two = 2
}

public enum AppThemeMode
{
    System,
    Light,
    Dark
}

public enum SubjectIndicatorMode
{
    AverageGrade,
    TargetGrade
}

public enum AppLanguage
{
    Russian,
    Belarusian,
    English
}