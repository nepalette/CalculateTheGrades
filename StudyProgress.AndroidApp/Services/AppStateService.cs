using StudyProgress.Core.Models;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.Services;

public sealed class AppStateService
{
    private readonly StudyDataSerializerService _serializer;
    private readonly string _storageFilePath;

    public AppStateService(
        GradeCalculatorService calculator,
        InputValidationService validator,
        StudyManagerService manager,
        StudyDataSerializerService serializer,
        AppLoggerService logger,
        LocalizationService localization)
    {
        Calculator = calculator;
        Validator = validator;
        Manager = manager;
        _serializer = serializer;
        Logger = logger;
        Localization = localization;

        _storageFilePath = Path.Combine(FileSystem.AppDataDirectory, "study_workspace.json");
        Workspace = _serializer.LoadJsonFromFile(_storageFilePath);

        Localization.CurrentLanguage = Workspace.Settings.Language;
        ApplyTheme(Workspace.Settings.Theme);
    }

    public GradeCalculatorService Calculator { get; }
    public InputValidationService Validator { get; }
    public StudyManagerService Manager { get; }
    public AppLoggerService Logger { get; }
    public LocalizationService Localization { get; }

    public StudyWorkspaceData Workspace { get; private set; }
    public double? OverallGoal { get; set; }

    public event Action? StateChanged;

    public int? RemainingDays => null;

    public void Save()
    {
        _serializer.SaveJsonToFile(_storageFilePath, Workspace);
        StateChanged?.Invoke();
    }

    public void ApplyTheme(AppThemeMode mode)
    {
        if (Application.Current is null)
            return;

        Application.Current.UserAppTheme = mode switch
        {
            AppThemeMode.Light => AppTheme.Light,
            AppThemeMode.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }
}