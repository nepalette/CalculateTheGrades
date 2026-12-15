using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;

namespace StudyProgress.AndroidApp.ViewModels;

public class SettingOptionItem : INotifyPropertyChanged
{
    private bool _isSelected;

    public string Id { get; init; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }

    public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class SettingsViewModel : INotifyPropertyChanged
{
    private readonly AppStateService? _appStateService;

    private bool _isGradingExpanded = true;
    private bool _isDecimalsExpanded = true;
    private bool _isThemeExpanded = true;
    private bool _isLanguageExpanded = true;

    private bool _roundSubjectAverage = true;
    private string _selectedGradingId = "ten";
    private string _selectedDecimalsId = "two";
    private string _selectedThemeId = "system";
    private string _selectedLanguageId = "ru";

    public ObservableCollection<SettingOptionItem> GradingOptions { get; } = [];
    public ObservableCollection<SettingOptionItem> DecimalOptions { get; } = [];
    public ObservableCollection<SettingOptionItem> ThemeOptions { get; } = [];
    public ObservableCollection<SettingOptionItem> LanguageOptions { get; } = [];

    public string VersionText => "V. 1-1";

    public string PageTitleText => T("Settings", "Налады", "Настройки");
    public string GradingHeaderText => T("Grading system", "Сістэма ацэньвання", "Система оценивания");
    public string DecimalsHeaderText => T("Decimal places", "Знакі пасля коскі", "Знаки после запятой");
    public string RoundingLabelText => T(
        "Round average\nper subject",
        "Акругляць сярэдні бал\nпа кожным прадмеце",
        "Округлять средний балл\nпо каждому предмету");
    public string ThemeHeaderText => T("Theme", "Тэма", "Тема");
    public string LanguageHeaderText => T("Language", "Мова", "Язык");
    public string ContactDeveloperText => T(
        "Contact developer",
        "Сувязь з распрацоўшчыцай",
        "Связь с разработчицей");

    public bool IsGradingExpanded
    {
        get => _isGradingExpanded;
        set { _isGradingExpanded = value; OnPropertyChanged(); }
    }

    public bool IsDecimalsExpanded
    {
        get => _isDecimalsExpanded;
        set { _isDecimalsExpanded = value; OnPropertyChanged(); }
    }

    public bool IsThemeExpanded
    {
        get => _isThemeExpanded;
        set { _isThemeExpanded = value; OnPropertyChanged(); }
    }

    public bool IsLanguageExpanded
    {
        get => _isLanguageExpanded;
        set { _isLanguageExpanded = value; OnPropertyChanged(); }
    }

    public string SelectedGradingSummary =>
        GradingOptions.FirstOrDefault(x => x.Id == _selectedGradingId)?.Title ?? string.Empty;

    public string SelectedDecimalsSummary =>
        DecimalOptions.FirstOrDefault(x => x.Id == _selectedDecimalsId)?.Title ?? string.Empty;

    public string SelectedThemeSummary =>
        ThemeOptions.FirstOrDefault(x => x.Id == _selectedThemeId)?.Title ?? string.Empty;

    public string SelectedLanguageSummary =>
        LanguageOptions.FirstOrDefault(x => x.Id == _selectedLanguageId)?.Title ?? string.Empty;

    public bool RoundSubjectAverage
    {
        get => _roundSubjectAverage;
        set
        {
            if (_roundSubjectAverage != value)
            {
                _roundSubjectAverage = value;
                OnPropertyChanged();
                SaveSettings();
            }
        }
    }

    public ICommand ToggleGradingCommand { get; private set; } = null!;
    public ICommand ToggleDecimalsCommand { get; private set; } = null!;
    public ICommand ToggleThemeCommand { get; private set; } = null!;
    public ICommand ToggleLanguageCommand { get; private set; } = null!;

    public ICommand SelectGradingCommand { get; private set; } = null!;
    public ICommand SelectDecimalsCommand { get; private set; } = null!;
    public ICommand SelectThemeCommand { get; private set; } = null!;
    public ICommand SelectLanguageCommand { get; private set; } = null!;

    public ICommand BackCommand { get; private set; } = null!;
    public ICommand ContactDeveloperCommand { get; private set; } = null!;

    public SettingsViewModel()
    {
        InitializeOptions();
        InitializeCommands();
    }

    public SettingsViewModel(AppStateService appStateService) : this()
    {
        _appStateService = appStateService;
        LoadFromAppState();
        RebuildLocalizedTexts();
    }

    private string T(string en, string be, string ru) =>
        _selectedLanguageId == "en" ? en :
        _selectedLanguageId == "be" ? be : ru;

    private void InitializeOptions()
    {
        GradingOptions.Clear();
        GradingOptions.Add(new SettingOptionItem { Id = "five", Title = "Пятибальная", Subtitle = "1..5" });
        GradingOptions.Add(new SettingOptionItem { Id = "ten", Title = "Десятибальная", Subtitle = "1..10" });
        GradingOptions.Add(new SettingOptionItem { Id = "twelve", Title = "Двенадцатибальная", Subtitle = "1..12" });

        DecimalOptions.Clear();
        DecimalOptions.Add(new SettingOptionItem { Id = "none", Title = "Без знаков", Subtitle = "4,222... = 4" });
        DecimalOptions.Add(new SettingOptionItem { Id = "one", Title = "Один знак", Subtitle = "4,222... = 4,2" });
        DecimalOptions.Add(new SettingOptionItem { Id = "two", Title = "Два знака", Subtitle = "4,222... = 4,22" });

        ThemeOptions.Clear();
        ThemeOptions.Add(new SettingOptionItem { Id = "system", Title = "Системная" });
        ThemeOptions.Add(new SettingOptionItem { Id = "light", Title = "Светлая" });
        ThemeOptions.Add(new SettingOptionItem { Id = "dark", Title = "Тёмная" });

        LanguageOptions.Clear();
        LanguageOptions.Add(new SettingOptionItem { Id = "ru", Title = "Русский" });
        LanguageOptions.Add(new SettingOptionItem { Id = "be", Title = "Беларускі" });
        LanguageOptions.Add(new SettingOptionItem { Id = "en", Title = "English" });

        RefreshAllSelections();
    }

    private void RebuildLocalizedTexts()
    {
        bool isEn = _selectedLanguageId == "en";
        bool isBe = _selectedLanguageId == "be";
        string decSample = isEn ? "4.222..." : "4,222...";

        var gradingMap = new Dictionary<string, (string Title, string Sub)>
        {
            ["five"] = (isEn ? "5-point scale" : isBe ? "Пяцібальная" : "Пятибальная", "1..5"),
            ["ten"] = (isEn ? "10-point scale" : isBe ? "Дзесяцібальная" : "Десятибальная", "1..10"),
            ["twelve"] = (isEn ? "12-point scale" : isBe ? "Дванаццацібальная" : "Двенадцатибальная", "1..12")
        };
        foreach (var item in GradingOptions)
        {
            if (gradingMap.TryGetValue(item.Id, out var pair))
            {
                item.Title = pair.Title;
                item.Subtitle = pair.Sub;
                NotifyItemChanged(item);
            }
        }

        var decimalMap = new Dictionary<string, (string Title, string Sub)>
        {
            ["none"] = (isEn ? "No decimals" : isBe ? "Без знакаў" : "Без знаков", $"{decSample} = 4"),
            ["one"] = (isEn ? "1 decimal" : isBe ? "Адзін знак" : "Один знак", isEn ? $"{decSample} = 4.2" : $"{decSample} = 4,2"),
            ["two"] = (isEn ? "2 decimals" : isBe ? "Два знакі" : "Два знака", isEn ? $"{decSample} = 4.22" : $"{decSample} = 4,22")
        };
        foreach (var item in DecimalOptions)
        {
            if (decimalMap.TryGetValue(item.Id, out var pair))
            {
                item.Title = pair.Title;
                item.Subtitle = pair.Sub;
                NotifyItemChanged(item);
            }
        }

        var themeMap = new Dictionary<string, string>
        {
            ["system"] = isEn ? "System" : isBe ? "Сістэмная" : "Системная",
            ["light"] = isEn ? "Light" : isBe ? "Светлая" : "Светлая",
            ["dark"] = isEn ? "Dark" : isBe ? "Цёмная" : "Тёмная"
        };
        foreach (var item in ThemeOptions)
        {
            if (themeMap.TryGetValue(item.Id, out var title))
            {
                item.Title = title;
                NotifyItemChanged(item);
            }
        }

        RefreshAllSelections();
        RaiseAllSummariesChanged();

        OnPropertyChanged(nameof(PageTitleText));
        OnPropertyChanged(nameof(GradingHeaderText));
        OnPropertyChanged(nameof(DecimalsHeaderText));
        OnPropertyChanged(nameof(RoundingLabelText));
        OnPropertyChanged(nameof(ThemeHeaderText));
        OnPropertyChanged(nameof(LanguageHeaderText));
        OnPropertyChanged(nameof(ContactDeveloperText));
    }

    private static void NotifyItemChanged(SettingOptionItem item)
    {
        var method = typeof(SettingOptionItem).GetMethod(
            "OnPropertyChanged",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        method?.Invoke(item, [nameof(SettingOptionItem.Title)]);
        method?.Invoke(item, [nameof(SettingOptionItem.Subtitle)]);
    }

    private void InitializeCommands()
    {
        ToggleGradingCommand = new Command(() => IsGradingExpanded = !IsGradingExpanded);
        ToggleDecimalsCommand = new Command(() => IsDecimalsExpanded = !IsDecimalsExpanded);
        ToggleThemeCommand = new Command(() => IsThemeExpanded = !IsThemeExpanded);
        ToggleLanguageCommand = new Command(() => IsLanguageExpanded = !IsLanguageExpanded);

        SelectGradingCommand = new Command<SettingOptionItem>(item =>
        {
            if (item is null) return;
            _selectedGradingId = item.Id;
            ApplySelection(GradingOptions, item.Id);
            OnPropertyChanged(nameof(SelectedGradingSummary));
            SaveSettings();
        });

        SelectDecimalsCommand = new Command<SettingOptionItem>(item =>
        {
            if (item is null) return;
            _selectedDecimalsId = item.Id;
            ApplySelection(DecimalOptions, item.Id);
            OnPropertyChanged(nameof(SelectedDecimalsSummary));
            SaveSettings();
        });

        SelectThemeCommand = new Command<SettingOptionItem>(item =>
        {
            if (item is null) return;
            _selectedThemeId = item.Id;
            ApplySelection(ThemeOptions, item.Id);
            OnPropertyChanged(nameof(SelectedThemeSummary));
            SaveSettings();
        });

        SelectLanguageCommand = new Command<SettingOptionItem>(item =>
        {
            if (item is null) return;
            _selectedLanguageId = item.Id;
            ApplySelection(LanguageOptions, item.Id);
            RebuildLocalizedTexts();
            SaveSettings();
        });

        BackCommand = new Command(async () =>
        {
            if (Shell.Current is not null)
                await Shell.Current.GoToAsync("..");
        });

        ContactDeveloperCommand = new Command(async () =>
        {
            const string mailWebUrl = "https://mail.google.com/mail/?view=cm&fs=1&to=anastasialash@gmail.com";
            try
            {
                await Launcher.Default.OpenAsync(new Uri(mailWebUrl));
            }
            catch
            {
                await Launcher.Default.OpenAsync("mailto:anastasialash@gmail.com");
            }
        });
    }

    private void LoadFromAppState()
    {
        if (_appStateService?.Workspace?.Settings is null)
            return;

        var settings = _appStateService.Workspace.Settings;

        _selectedGradingId = (int)settings.GradingScale switch
        {
            5 => "five",
            12 => "twelve",
            _ => "ten"
        };

        _selectedDecimalsId = (int)settings.DecimalPlaces switch
        {
            0 => "none",
            1 => "one",
            _ => "two"
        };

        _roundSubjectAverage = GetBoolSetting(settings, "RoundSubjectAverage", "RoundGrades", "IsRoundingEnabled") ?? true;

        _selectedThemeId = settings.Theme switch
        {
            AppThemeMode.Light => "light",
            AppThemeMode.Dark => "dark",
            _ => "system"
        };

        _selectedLanguageId = MapLanguageToId(settings.Language);

        RefreshAllSelections();
        RaiseAllSummariesChanged();
    }

    private void SaveSettings()
    {
        if (_appStateService?.Workspace?.Settings is null)
            return;

        var settings = _appStateService.Workspace.Settings;

        int scaleInt = _selectedGradingId switch
        {
            "five" => 5,
            "twelve" => 12,
            _ => 10
        };
        SetNumericOrEnumProperty(settings, "GradingScale", scaleInt);

        int decimalsInt = _selectedDecimalsId switch
        {
            "none" => 0,
            "one" => 1,
            _ => 2
        };
        SetNumericOrEnumProperty(settings, "DecimalPlaces", decimalsInt);

        SetBoolSetting(settings, _roundSubjectAverage, "RoundSubjectAverage", "RoundGrades", "IsRoundingEnabled");

        var themeMode = _selectedThemeId switch
        {
            "light" => AppThemeMode.Light,
            "dark" => AppThemeMode.Dark,
            _ => AppThemeMode.System
        };
        settings.Theme = themeMode;
        _appStateService.ApplyTheme(themeMode);

        AppLanguage selectedLang = MapIdToLanguage(_selectedLanguageId);
        settings.Language = selectedLang;

        ApplyLanguageToLocalizationService(_appStateService.Localization, selectedLang, _selectedLanguageId);

        _appStateService.Save();
    }

    private static void ApplyLanguageToLocalizationService(object localization, AppLanguage langEnum, string langId)
    {
        var type = localization.GetType();
        foreach (var propName in new[] { "CurrentLanguage", "Language", "SelectedLanguage", "CultureCode" })
        {
            var prop = type.GetProperty(propName);
            if (prop is null || !prop.CanWrite) continue;

            if (prop.PropertyType == typeof(AppLanguage))
            {
                prop.SetValue(localization, langEnum);
                return;
            }
            if (prop.PropertyType == typeof(string))
            {
                prop.SetValue(localization, langId);
                return;
            }
        }

        var setLangMethod = type.GetMethod("SetLanguage") ?? type.GetMethod("ApplyLanguage");
        if (setLangMethod is not null)
        {
            var pars = setLangMethod.GetParameters();
            if (pars.Length == 1 && pars[0].ParameterType == typeof(AppLanguage))
                setLangMethod.Invoke(localization, [langEnum]);
            else if (pars.Length == 1 && pars[0].ParameterType == typeof(string))
                setLangMethod.Invoke(localization, [langId]);
        }
    }

    private static string MapLanguageToId(AppLanguage language)
    {
        string name = language.ToString().ToLowerInvariant();
        if (name.Contains("be") || name.Contains("bel"))
            return "be";
        if (name.Contains("en"))
            return "en";
        return "ru";
    }

    private static AppLanguage MapIdToLanguage(string id)
    {
        string[] candidates = id switch
        {
            "be" => ["Belarusian", "Be", "Bel", "BE"],
            "en" => ["English", "En", "EN"],
            _ => ["Russian", "Ru", "RU"]
        };

        foreach (var candidate in candidates)
        {
            if (Enum.TryParse(typeof(AppLanguage), candidate, ignoreCase: true, out var parsed) && parsed is AppLanguage lang)
                return lang;
        }

        var values = Enum.GetValues(typeof(AppLanguage));
        if (id == "be" && values.Length > 1)
            return (AppLanguage)values.GetValue(1)!;
        if (id == "en" && values.Length > 2)
            return (AppLanguage)values.GetValue(2)!;

        return (AppLanguage)values.GetValue(0)!;
    }

    private static bool? GetBoolSetting(object target, params string[] names)
    {
        foreach (var name in names)
        {
            var prop = target.GetType().GetProperty(name);
            if (prop?.GetValue(target) is bool b)
                return b;
        }
        return null;
    }

    private static void SetBoolSetting(object target, bool value, params string[] names)
    {
        foreach (var name in names)
        {
            var prop = target.GetType().GetProperty(name);
            if (prop is not null && prop.CanWrite && prop.PropertyType == typeof(bool))
            {
                prop.SetValue(target, value);
                return;
            }
        }
    }

    private static void SetNumericOrEnumProperty(object target, string propName, int rawValue)
    {
        var prop = target.GetType().GetProperty(propName);
        if (prop is null || !prop.CanWrite)
            return;

        if (prop.PropertyType.IsEnum)
        {
            object enumVal = Enum.ToObject(prop.PropertyType, rawValue);
            prop.SetValue(target, enumVal);
            return;
        }

        if (prop.PropertyType == typeof(int))
            prop.SetValue(target, rawValue);
        else if (prop.PropertyType == typeof(double))
            prop.SetValue(target, (double)rawValue);
    }

    private void RefreshAllSelections()
    {
        ApplySelection(GradingOptions, _selectedGradingId);
        ApplySelection(DecimalOptions, _selectedDecimalsId);
        ApplySelection(ThemeOptions, _selectedThemeId);
        ApplySelection(LanguageOptions, _selectedLanguageId);
    }

    private void RaiseAllSummariesChanged()
    {
        OnPropertyChanged(nameof(SelectedGradingSummary));
        OnPropertyChanged(nameof(SelectedDecimalsSummary));
        OnPropertyChanged(nameof(SelectedThemeSummary));
        OnPropertyChanged(nameof(SelectedLanguageSummary));
        OnPropertyChanged(nameof(RoundSubjectAverage));
    }

    private static void ApplySelection(IEnumerable<SettingOptionItem> items, string selectedId)
    {
        foreach (var item in items)
        {
            var shouldBeSelected = item.Id == selectedId;
            if (item.IsSelected != shouldBeSelected)
                item.IsSelected = shouldBeSelected;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}