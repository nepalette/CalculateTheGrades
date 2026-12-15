using System.Drawing;
using System.Globalization;

namespace StudyProgress.AndroidApp.Services;

public enum GradingScaleType
{
    FivePoint = 5,
    TenPoint = 10,
    TwelvePoint = 12
}

public sealed class GradePaletteService
{
    private const string EmptyHex = "#DDDBE0";

    private static readonly Dictionary<int, string> FivePointPalette = new()
    {
        [1] = "#FF9C9C",
        [2] = "#F1CA91",
        [3] = "#D1E387",
        [4] = "#8FD57C",
        [5] = "#72C793"
    };

    private static readonly Dictionary<int, string> TenPointPalette = new()
    {
        [1] = "#FF9C9C",
        [2] = "#F9B197",
        [3] = "#F3C593",
        [4] = "#ECD98E",
        [5] = "#E1E689",
        [6] = "#C2E084",
        [7] = "#A5DA80",
        [8] = "#88D47B",
        [9] = "#76CD81",
        [10] = "#72C793"
    };

    private static readonly Dictionary<int, string> TwelvePointPalette = new()
    {
        [1] = "#FF9C9C",
        [2] = "#FAAD98",
        [3] = "#F5BE94",
        [4] = "#F0CE90",
        [5] = "#EBDE8C",
        [6] = "#DEE689",
        [7] = "#C5E185",
        [8] = "#ADDC81",
        [9] = "#95D67D",
        [10] = "#7ED179",
        [11] = "#76CC84",
        [12] = "#72C793"
    };

    public string GetHexColor(double? score, GradingScaleType scale)
    {
        if (score is null || double.IsNaN(score.Value) || double.IsInfinity(score.Value))
            return EmptyHex;

        int maxGrade = (int)scale;
        int rounded = (int)Math.Round(score.Value, 0, MidpointRounding.AwayFromZero);
        int clamped = Math.Clamp(rounded, 1, maxGrade);

        var palette = GetPalette(scale);
        return palette.TryGetValue(clamped, out var hex) ? hex : EmptyHex;
    }

    public string GetHexColorFromText(string? scoreText, GradingScaleType scale)
    {
        if (string.IsNullOrWhiteSpace(scoreText))
            return EmptyHex;

        string normalized = scoreText.Trim().Replace(',', '.');
        if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            return GetHexColor(parsed, scale);

        return EmptyHex;
    }

    public Color GetColor(double? score, GradingScaleType scale)
    {
        var hex = GetHexColor(score, scale);
        try { return ColorTranslator.FromHtml(hex); }
        catch { return ColorTranslator.FromHtml(EmptyHex); }
    }

    public Color GetColorFromText(string? scoreText, GradingScaleType scale)
    {
        var hex = GetHexColorFromText(scoreText, scale);
        try { return ColorTranslator.FromHtml(hex); }
        catch { return ColorTranslator.FromHtml(EmptyHex); }
    }

    private static Dictionary<int, string> GetPalette(GradingScaleType scale) => scale switch
    {
        GradingScaleType.FivePoint => FivePointPalette,
        GradingScaleType.TwelvePoint => TwelvePointPalette,
        _ => TenPointPalette
    };
}