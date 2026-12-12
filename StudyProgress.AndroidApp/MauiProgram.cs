using Microsoft.Extensions.Logging;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        string logPath = Path.Combine(FileSystem.AppDataDirectory, "logs", "app.log");
        var logger = new AppLoggerService(logPath);

        builder.Services.AddSingleton(logger);
        builder.Services.AddSingleton<GradeCalculatorService>();
        builder.Services.AddSingleton<InputValidationService>();
        builder.Services.AddSingleton<StudyManagerService>();
        builder.Services.AddSingleton<StudyDataSerializerService>();
        builder.Services.AddSingleton<LocalizationService>();
        builder.Services.AddSingleton<AppStateService>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}