using System.Globalization;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.Converters;

public sealed class GradeTierToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var tier = value is GradeColorTier t ? t : GradeColorTier.None;
        string key = tier switch
        {
            GradeColorTier.VeryLow => "GradeVeryLowBg",
            GradeColorTier.Low => "GradeLowBg",
            GradeColorTier.MediumLow => "GradeMediumLowBg",
            GradeColorTier.Medium => "GradeMediumBg",
            GradeColorTier.Good => "GradeGoodBg",
            GradeColorTier.High => "GradeHighBg",
            _ => "GradeNoneBg"
        };

        if (Application.Current?.Resources.TryGetValue(key, out object? colorObj) == true && colorObj is Color color)
            return color;

        return Colors.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class DeltaToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double delta)
        {
            string key = delta >= 0 ? "DeltaPositiveText" : "DeltaNegativeText";
            if (Application.Current?.Resources.TryGetValue(key, out object? colorObj) == true && colorObj is Color color)
                return color;
        }

        return Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b ? !b : false;
}

public sealed class BoolToThicknessConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b && b ? new Thickness(2) : new Thickness(0);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}