using System.Globalization;
using System.Text.Json;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.Services;

public sealed class AppStateService
{
    private readonly StudyDataSerializerService _serializer;
    private readonly string _storageFilePath;
    private readonly string _deadlineFilePath;
    private DateTime? _deadlineDate;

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
        _deadlineFilePath = Path.Combine(FileSystem.AppDataDirectory, "deadline_state.json");

        Workspace = _serializer.LoadJsonFromFile(_storageFilePath);
        _deadlineDate = LoadDeadlineDate();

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

    public DateTime? DeadlineDate
    {
        get => _deadlineDate;
        set
        {
            _deadlineDate = value?.Date;
            SaveDeadlineDate(_deadlineDate);
        }
    }

    public event Action? StateChanged;

    public int? RemainingDays =>
        _deadlineDate.HasValue
            ? Math.Max(0, (_deadlineDate.Value.Date - DateTime.Today).Days)
            : null;

    public bool IsRoundingEnabled
    {
        get
        {
            var prop = Workspace.Settings.GetType().GetProperty("RoundSubjectAverage")
                       ?? Workspace.Settings.GetType().GetProperty("RoundGrades")
                       ?? Workspace.Settings.GetType().GetProperty("IsRoundingEnabled");
            return prop?.GetValue(Workspace.Settings) is bool b ? b : true;
        }
        set
        {
            var prop = Workspace.Settings.GetType().GetProperty("RoundSubjectAverage")
                       ?? Workspace.Settings.GetType().GetProperty("RoundGrades")
                       ?? Workspace.Settings.GetType().GetProperty("IsRoundingEnabled");
            if (prop is not null && prop.CanWrite)
                prop.SetValue(Workspace.Settings, value);
        }
    }

    public string FormatScore(double? value, bool? forceRounding = null)
    {
        if (!value.HasValue || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            return "—";

        bool shouldRound = forceRounding ?? IsRoundingEnabled;
        int decimals = Math.Clamp((int)Workspace.Settings.DecimalPlaces, 0, 2);

        if (!shouldRound)
            return value.Value.ToString("0.################", CultureInfo.CurrentCulture);

        double rounded = Math.Round(value.Value, decimals, MidpointRounding.AwayFromZero);
        string format = decimals switch
        {
            0 => "0",
            1 => "0.0",
            _ => "0.00"
        };

        return rounded.ToString(format, CultureInfo.CurrentCulture);
    }

    public void Save()
    {
        SaveDeadlineDate(_deadlineDate);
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

    private DateTime? LoadDeadlineDate()
    {
        try
        {
            if (!File.Exists(_deadlineFilePath))
                return null;

            var json = File.ReadAllText(_deadlineFilePath);
            var parsed = JsonSerializer.Deserialize<DeadlineStorageModel>(json);
            return parsed?.DeadlineDate?.Date;
        }
        catch
        {
            return null;
        }
    }

    private void SaveDeadlineDate(DateTime? date)
    {
        try
        {
            var dir = Path.GetDirectoryName(_deadlineFilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var payload = new DeadlineStorageModel { DeadlineDate = date?.Date };
            var json = JsonSerializer.Serialize(payload);
            File.WriteAllText(_deadlineFilePath, json);
        }
        catch
        {
            // Игнорируем ошибку записи, чтобы не прерывать сохранение состояния
        }
    }

    private sealed class DeadlineStorageModel
    {
        public DateTime? DeadlineDate { get; set; }
    }
}