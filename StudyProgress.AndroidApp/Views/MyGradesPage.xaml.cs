using System.ComponentModel;
using System.Globalization;
using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace StudyProgress.AndroidApp.Views;

public enum GradeKeypadPreset
{
    NumericComma,     // 1..9, ',', '0', '<-'
    ScaleWithSlash,   // 1..9, '/', '10', '<-'
    CompactComma,     // 1..5, '0', ',', '<-'
    CompactSlash,     // 1..5, '0', '/', '<-'
    TwelveWithComma   // 1..12, ',', '0', '<-'
}

public partial class MyGradesPage : ContentPage
{
    private const int GradeColumns = 7;
    private const double GradeTileHeight = 38;

    private readonly AppStateService _state;
    private readonly SubjectItem _subject;
    private readonly SubjectDetailViewModel _viewModel;
    private readonly GradePaletteService _paletteService = new();
    private readonly MauiGradeColorProvider _gradeColorProvider;

    private string _draftInput = string.Empty;
    private GradeKeypadPreset _keypadPreset = GradeKeypadPreset.ScaleWithSlash;
    private DetailGradeSection _activeSection = DetailGradeSection.Current;
    private GradeEntry? _selectedEntry;

    public MyGradesPage(
        AppStateService state,
        SubjectItem subject,
        GradeKeypadPreset preset = GradeKeypadPreset.ScaleWithSlash)
    {
        InitializeComponent();
        _state = state;
        _subject = subject;
        _keypadPreset = preset;
        _gradeColorProvider = new MauiGradeColorProvider(_paletteService);
        _viewModel = new SubjectDetailViewModel(state, subject);
        BindingContext = _viewModel;

        RefreshAllViews();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _state.StateChanged -= OnStateChanged;
        _state.StateChanged += OnStateChanged;
        _state.Localization.PropertyChanged -= OnLocalizationChanged;
        _state.Localization.PropertyChanged += OnLocalizationChanged;

        RefreshAllViews();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _state.StateChanged -= OnStateChanged;
        _state.Localization.PropertyChanged -= OnLocalizationChanged;
    }

    private void OnLocalizationChanged(object? sender, PropertyChangedEventArgs e)
        => OnStateChanged();

    private void OnStateChanged()
    {
        MainThread.BeginInvokeOnMainThread(RefreshAllViews);
    }

    private void RefreshAllViews()
    {
        ApplyLocalization();
        _viewModel.Refresh();
        UpdateSectionSelectionVisuals();
        SyncKeypadPresetAndRebuild();
        RefreshSummaryHeader();
        RefreshGradesLists();
    }

    private GradeKeypadPreset ResolveKeypadPresetFromScale()
    {
        int scale = (int?)_state.Workspace?.Settings?.GradingScale ?? 10;
        bool useSlash = _keypadPreset is GradeKeypadPreset.ScaleWithSlash or GradeKeypadPreset.CompactSlash;

        return scale switch
        {
            <= 5 => useSlash ? GradeKeypadPreset.CompactSlash : GradeKeypadPreset.CompactComma,
            >= 12 => GradeKeypadPreset.TwelveWithComma,
            _ => useSlash ? GradeKeypadPreset.ScaleWithSlash : GradeKeypadPreset.NumericComma
        };
    }

    private void SyncKeypadPresetAndRebuild()
    {
        _keypadPreset = ResolveKeypadPresetFromScale();
        BuildKeypad();
    }

    private string GetCurrentLanguageCode()
    {
        var rawLang = _state.Workspace?.Settings?.Language.ToString().ToLowerInvariant() ?? string.Empty;
        if (rawLang.Contains("be") || rawLang.Contains("bel"))
            return "be";
        if (rawLang.Contains("en"))
            return "en";

        var locProp = _state.Localization.GetType().GetProperty("CurrentLanguage")
                      ?? _state.Localization.GetType().GetProperty("Language")
                      ?? _state.Localization.GetType().GetProperty("CultureCode");
        var locVal = locProp?.GetValue(_state.Localization)?.ToString()?.ToLowerInvariant() ?? string.Empty;
        if (locVal.Contains("be") || locVal.Contains("bel"))
            return "be";
        if (locVal.Contains("en"))
            return "en";

        return "ru";
    }

    private void ApplyLocalization()
    {
        string code = GetCurrentLanguageCode();
        bool isEn = code == "en";
        bool isBe = code == "be";

        PageTitleLabel.Text = isEn ? "My grades" : isBe ? "Мае адзнакі" : "Мои оценки";
        AvgMetricLabel.Text = isEn ? "Avg. score" : isBe ? "Сяр. бал" : "Ср. балл";
        GradeMetricLabel.Text = isEn ? "Grade" : isBe ? "Адзнака" : "Оценка";
        GoalMetricLabel.Text = isEn ? "Goal" : isBe ? "Мэта" : "Цель";

        CurrentGradesSectionLabel.Text = isEn ? "Current grades" : isBe ? "Бягучыя адзнакі" : "Текущие оценки";
        WorksGradesSectionLabel.Text = isEn ? "Works" : isBe ? "Працы" : "Работы";

        HowItWorksTitleLabel.Text = isEn ? "How it works" : isBe ? "Як гэта працуе" : "Как это работает";

        if (isEn)
        {
            HowItWorksP1Label.Text = "The current average score is calculated by summing all entered grades in \"Current grades\" and dividing by their count, rounded using standard rounding rules.";
            HowItWorksP2Label.Text = "If the final grade is based solely on current grades, leave \"Works\" empty. In this case, the current average is the overall average and determines the rounded final grade.";
            HowItWorksP3Label.Text = "If tests, labs, or other works also affect the outcome, enter their grades in \"Works\". The overall average is then calculated as (current average + sum of works) / (count of works + 1).";
            HowItWorksP4Label.Text = "The overall average score and final grade are displayed at the top of the screen.";
        }
        else if (isBe)
        {
            HowItWorksP1Label.Text = "Бягучы сярэдні бал лічыцца так: усе ўведзеныя адзнакі ў полі «Бягучыя адзнакі» сумуюцца і дзеляцца на іх колькасць. Вынік акругляецца па стандартных матэматычных правілах.";
            HowItWorksP2Label.Text = "Калі выніковая адзнака па прадмеце выстаўляецца толькі на аснове бягучага сярэдняга бала, поле «Працы» лепш пакінуць пустым. Тады бягучы сярэдні бал лічыцца агульным і па ім вызначаецца выніковая адзнака.";
            HowItWorksP3Label.Text = "Калі акрамя бягучых адзнак ёсць кантрольныя, лабараторныя або іншыя працы, якія ўплываюць на вынік — упішыце іх у поле «Працы». Агульны сярэдні бал тады роўны: (бягучы сярэдні бал + сума прац) / (колькасць прац + 1).";
            HowItWorksP4Label.Text = "Агульны сярэдні бал і выніковая адзнака адлюстроўваюцца ўверсе экрана.";
        }
        else
        {
            HowItWorksP1Label.Text = "Текущий средний балл рассчитывается следующим образом: все введённые оценки в поле «Текущие оценки» суммируются и делятся на их количество. Результат округляется по стандартным математическим правилам.";
            HowItWorksP2Label.Text = "Если итоговая оценка по предмету выставляется исключительно на основе текущего среднего балла, поле «Работы» следует оставить пустым. Таким образом, текущий средний балл будет считаться общим средним баллом и, исходя из него, будет посчитана итоговая оценка (округлённый средний балл).";
            HowItWorksP3Label.Text = "Если кроме текущих оценок есть ещё контрольные, лабораторные или другие работы, которые влияют на итог — впишите их оценки в поле «Работы». В этом случае общий средний балл будет рассчитан таким образом: текущий средний балл суммируется со всеми оценками из поля «Работы» и делится на их количество плюс один.";
            HowItWorksP4Label.Text = "Общий средний балл и итоговая оценка отображаются вверху экрана.";
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private void OnInfoClicked(object? sender, EventArgs e)
    {
        HowItWorksOverlay.IsVisible = true;
    }

    private void OnBackdropTapped(object? sender, TappedEventArgs e)
    {
        HowItWorksOverlay.IsVisible = false;
    }

    private void OnCurrentSectionTapped(object? sender, TappedEventArgs e)
    {
        _activeSection = DetailGradeSection.Current;
        _draftInput = string.Empty;
        UpdateSectionSelectionVisuals();
    }

    private void OnWorksSectionTapped(object? sender, TappedEventArgs e)
    {
        _activeSection = DetailGradeSection.Works;
        _draftInput = string.Empty;
        UpdateSectionSelectionVisuals();
    }

    private void UpdateSectionSelectionVisuals()
    {
        var selectedColor = MauiColor.FromArgb("#F0F3FF");
        var normalColor = MauiColor.FromArgb("#F6F6F6");

        CurrentGradesCard.BackgroundColor = _activeSection == DetailGradeSection.Current
            ? selectedColor
            : normalColor;

        WorksGradesCard.BackgroundColor = _activeSection == DetailGradeSection.Works
            ? selectedColor
            : normalColor;
    }

    public void SetKeypadPreset(GradeKeypadPreset preset)
    {
        _keypadPreset = preset;
        BuildKeypad();
    }

    private double? CalculateSubjectAverageCustom()
    {
        var currentValues = _subject.Grades
            .Where(g => !IsWorkEntry(g))
            .Select(g => g.Value)
            .ToList();

        var workValues = _subject.Grades
            .Where(IsWorkEntry)
            .Select(g => g.Value)
            .ToList();

        if (currentValues.Count == 0 && workValues.Count == 0)
            return null;

        if (currentValues.Count == 0)
            return workValues.Average();

        double currentAvg = currentValues.Average();

        if (workValues.Count == 0)
            return currentAvg;

        return (currentAvg + workValues.Sum()) / (workValues.Count + 1.0);
    }

    private static bool IsWorkEntry(GradeEntry entry) =>
        entry.Label.StartsWith("[Work]", StringComparison.OrdinalIgnoreCase);

    private void RefreshSummaryHeader()
    {
        var settings = _state.Workspace.Settings;
        var scale = GetCurrentScale();
        double? avg = CalculateSubjectAverageCustom();

        if (avg.HasValue)
        {
            string fmt = settings.DecimalPlaces == DecimalPlacesMode.Two ? "0.00" : "0.0";
            AverageScoreLabel.Text = avg.Value.ToString(fmt, CultureInfo.CurrentCulture);
            AverageScoreLabel.TextColor = _gradeColorProvider.GetMauiColor(avg.Value, scale);

            int rounded = Math.Clamp(
                (int)Math.Round(avg.Value, 0, MidpointRounding.AwayFromZero),
                1,
                (int)scale);
            FinalGradeLabel.Text = rounded.ToString(CultureInfo.CurrentCulture);
            FinalGradeLabel.TextColor = _gradeColorProvider.GetMauiColor(rounded, scale);
        }
        else
        {
            AverageScoreLabel.Text = "—";
            AverageScoreLabel.TextColor = MauiColor.FromArgb("#1C1B1F");
            FinalGradeLabel.Text = "—";
            FinalGradeLabel.TextColor = MauiColor.FromArgb("#79747E");
        }

        TargetScoreLabel.TextColor = _subject.TargetGrade.HasValue
            ? _gradeColorProvider.GetMauiColor(_subject.TargetGrade.Value, scale)
            : MauiColor.FromArgb("#79747E");
    }

    private void RefreshGradesLists()
    {
        if (_selectedEntry is not null && !_subject.Grades.Contains(_selectedEntry))
            _selectedEntry = null;

        var currentEntries = _subject.Grades.Where(g => !IsWorkEntry(g)).ToList();
        var workEntries = _subject.Grades.Where(IsWorkEntry).ToList();

        PopulateGradeGrid(CurrentGradesGrid, currentEntries);
        PopulateGradeGrid(WorksGradesGrid, workEntries);
    }

    private void PopulateGradeGrid(Grid grid, IReadOnlyList<GradeEntry> entries)
    {
        grid.RowDefinitions.Clear();
        grid.ColumnDefinitions.Clear();
        grid.Children.Clear();

        grid.ColumnSpacing = 8;
        grid.RowSpacing = 8;

        for (int c = 0; c < GradeColumns; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        int rows = Math.Max(1, (int)Math.Ceiling(entries.Count / (double)GradeColumns));
        for (int r = 0; r < rows; r++)
            grid.RowDefinitions.Add(new RowDefinition(new GridLength(GradeTileHeight)));

        var scale = GetCurrentScale();
        var decimals = _state.Workspace.Settings.DecimalPlaces;

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            int row = i / GradeColumns;
            int col = i % GradeColumns;
            bool isSelected = ReferenceEquals(_selectedEntry, entry);

            var tile = new Border
            {
                HeightRequest = GradeTileHeight,
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                StrokeThickness = isSelected ? 2 : 0,
                Stroke = isSelected
                    ? new SolidColorBrush(MauiColor.FromArgb("#1C1B1F"))
                    : Brush.Transparent,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 9 },
                BackgroundColor = _gradeColorProvider.GetMauiColor(entry.Value, scale),
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                Content = new Label
                {
                    Text = _state.Calculator.FormatGrade(entry.Value, decimals),
                    FontSize = 13,
                    TextColor = MauiColor.FromArgb("#1C1B1F"),
                    Margin = new Thickness(0),
                    Padding = new Thickness(0),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    LineBreakMode = LineBreakMode.NoWrap
                }
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                _selectedEntry = ReferenceEquals(_selectedEntry, entry) ? null : entry;
                _activeSection = IsWorkEntry(entry)
                    ? DetailGradeSection.Works
                    : DetailGradeSection.Current;
                UpdateSectionSelectionVisuals();
                RefreshGradesLists();
            };
            tile.GestureRecognizers.Add(tap);

            Grid.SetRow(tile, row);
            Grid.SetColumn(tile, col);
            grid.Children.Add(tile);
        }
    }

    private void BuildKeypad()
    {
        KeypadGrid.RowDefinitions.Clear();
        KeypadGrid.Children.Clear();

        string[][] rows = _keypadPreset switch
        {
            GradeKeypadPreset.NumericComma =>
            [
                ["1", "2", "3"],
                ["4", "5", "6"],
                ["7", "8", "9"],
                ["", "0", "BACK"]
            ],
            GradeKeypadPreset.CompactComma =>
            [
                ["1", "2", "3"],
                ["4", "5", "0"],
                ["", "BACK", ""]
            ],
            GradeKeypadPreset.CompactSlash =>
            [
                ["1", "2", "3"],
                ["4", "5", "0"],
                ["", "BACK", ""]
            ],
            GradeKeypadPreset.TwelveWithComma =>
            [
                ["1", "2", "3"],
                ["4", "5", "6"],
                ["7", "8", "9"],
                ["10", "11", "12"],
                ["", "0", "BACK"]
            ],
            _ =>
            [
                ["1", "2", "3"],
                ["4", "5", "6"],
                ["7", "8", "9"],
                ["", "10", "BACK"]
            ]
        };

        for (int r = 0; r < rows.Length; r++)
            KeypadGrid.RowDefinitions.Add(new RowDefinition(new GridLength(46)));

        for (int r = 0; r < rows.Length; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                string key = rows[r][c];
                if (string.IsNullOrEmpty(key))
                    continue;

                var btn = new Button
                {
                    Text = key == "BACK" ? "←" : key,
                    FontSize = 18,
                    HeightRequest = 46,
                    CornerRadius = 12,
                    BackgroundColor = MauiColor.FromArgb("#FFFFFF"),
                    TextColor = MauiColor.FromArgb("#1C1B1F"),
                    Padding = 0
                };

                btn.Clicked += (_, _) => OnKeypadKeyPressed(key);
                Grid.SetRow(btn, r);
                Grid.SetColumn(btn, c);
                KeypadGrid.Children.Add(btn);
            }
        }
    }

    private void OnKeypadKeyPressed(string key)
    {
        if (key == "BACK")
        {
            if (_selectedEntry is not null)
            {
                _subject.Grades.Remove(_selectedEntry);
                _selectedEntry = null;
                _state.Save();
                _viewModel.Refresh();
                RefreshSummaryHeader();
                RefreshGradesLists();
                return;
            }

            if (_draftInput.Length > 0)
                _draftInput = _draftInput[..^1];
            return;
        }

        _selectedEntry = null;

        if (key == ",")
        {
            if (!_draftInput.Contains(',') && !_draftInput.Contains('.'))
                _draftInput += _draftInput.Length == 0 ? "0," : ",";
            return;
        }

        if (key == "/")
        {
            if (!_draftInput.Contains('/'))
                _draftInput += "/";
            return;
        }

        if (double.TryParse(
            (_draftInput + key).Replace(',', '.'),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out double parsed))
        {
            double maxScale = (double)_state.Workspace.Settings.GradingScale;
            if (parsed >= 0 && parsed <= maxScale)
            {
                _draftInput += key;

                string label = _activeSection == DetailGradeSection.Works
                    ? "[Work]"
                    : string.Empty;

                _subject.Grades.Add(new GradeEntry
                {
                    Value = parsed,
                    Date = DateTime.Today,
                    Label = label
                });

                _state.Save();
                _viewModel.Refresh();
                RefreshSummaryHeader();
                RefreshGradesLists();
                _draftInput = string.Empty;
            }
        }
    }

    private GradingScaleType GetCurrentScale() => (int)_state.Workspace.Settings.GradingScale switch
    {
        5 => GradingScaleType.FivePoint,
        12 => GradingScaleType.TwelvePoint,
        _ => GradingScaleType.TenPoint
    };
}