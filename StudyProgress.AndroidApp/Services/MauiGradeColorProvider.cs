using StudyProgress.AndroidApp.Services;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace StudyProgress.AndroidApp.Services;

public sealed class MauiGradeColorProvider
{
    private readonly GradePaletteService _paletteService;

    public MauiGradeColorProvider(GradePaletteService paletteService)
    {
        _paletteService = paletteService;
    }

    public MauiColor GetMauiColor(double? score, GradingScaleType scale)
    {
        var hex = _paletteService.GetHexColor(score, scale);
        return MauiColor.TryParse(hex, out var color)
            ? color
            : MauiColor.FromArgb("#DDDBE0");
    }

    public MauiColor GetMauiColorFromText(string? scoreText, GradingScaleType scale)
    {
        var hex = _paletteService.GetHexColorFromText(scoreText, scale);
        return MauiColor.TryParse(hex, out var color)
            ? color
            : MauiColor.FromArgb("#DDDBE0");
    }
}