using System.Globalization;
using System.Reflection;
using System.Windows.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;
using StudyProgress.AndroidApp.Views;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace StudyProgress.AndroidApp;

public partial class MainPage : ContentPage
{
    private readonly AppStateService _state;
    private readonly MainViewModel _viewModel;
    private readonly GradePaletteService _paletteService = new();
    private readonly MauiGradeColorProvider _gradeColorProvider;
    private readonly List<WeakReference<Border>> _trackedBadges = [];

    private object? _pendingDeleteSubject;
    private int? _draftMainGoal;
    private DateTime? _savedDeadlineDate;

    public MainPage(AppStateService state, MainViewModel? viewModel = null)
    {
        InitializeComponent();
        _state = state;
        _gradeColorProvider = new MauiGradeColorProvider(_paletteService);
        _viewModel = viewModel ?? new MainViewModel(state);
        BindingContext = _viewModel;
        _state.StateChanged += OnStateChanged;
    }

    private void OnStateChanged()
    {
        MainThread.BeginInvokeOnMainThread(ApplyPaletteColors);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshViewModel();
        ApplyPaletteColors();
    }

    private void ApplyPaletteColors()
    {
        var scale = GetCurrentScale();
        var neutralCardColor = MauiColor.FromArgb("#F6F6F6");

        var avgText = OverallAverageValueLabel.Text;
        double? avgVal = TryParseScore(avgText);

        AverageSummaryCard.BackgroundColor = IsMissingScore(avgText)
            ? neutralCardColor
            : ResolveColorForText(avgText, scale, neutralCardColor);

        var goalText = OverallGoalValueLabel.Text;
        double? goalVal = TryParseScore(goalText);

        if (IsMissingScore(goalText) || !goalVal.HasValue)
        {
            GoalSummaryCard.BackgroundColor = neutralCardColor;
        }
        else if (avgVal.HasValue)
        {
            bool isReached = avgVal.Value >= goalVal.Value;
            double paletteSample = isReached ? (double)scale : 1.0;
            GoalSummaryCard.BackgroundColor = _gradeColorProvider.GetMauiColor(paletteSample, scale);
        }
        else
        {
            GoalSummaryCard.BackgroundColor = _gradeColorProvider.GetMauiColor(1.0, scale);
        }

        UpdateDeadlineCardVisuals();

        for (int i = _trackedBadges.Count - 1; i >= 0; i--)
        {
            if (!_trackedBadges[i].TryGetTarget(out var badge))
            {
                _trackedBadges.RemoveAt(i);
                continue;
            }

            UpdateSubjectAverageBadge(badge, badge.BindingContext);
        }
    }

    private void OnSubjectAverageBadgeLoaded(object? sender, EventArgs e)
    {
        if (sender is not Border badge)
            return;

        if (!_trackedBadges.Any(w => w.TryGetTarget(out var existing) && ReferenceEquals(existing, badge)))
        {
            _trackedBadges.Add(new WeakReference<Border>(badge));
        }

        badge.BindingContextChanged -= OnSubjectAverageBadgeBindingContextChanged;
        badge.BindingContextChanged += OnSubjectAverageBadgeBindingContextChanged;

        UpdateSubjectAverageBadge(badge, badge.BindingContext);
    }

    private void OnSubjectAverageBadgeBindingContextChanged(object? sender, EventArgs e)
    {
        if (sender is Border badge)
            UpdateSubjectAverageBadge(badge, badge.BindingContext);
    }

    private void UpdateSubjectAverageBadge(Border badge, object? item)
    {
        var scale = GetCurrentScale();
        var neutralColor = MauiColor.FromArgb("#FFFFFF");

        if (item is null)
        {
            badge.BackgroundColor = neutralColor;
            return;
        }

        double? numericAvg = ExtractNumericAverage(item);
        if (numericAvg.HasValue)
        {
            badge.BackgroundColor = _gradeColorProvider.GetMauiColor(numericAvg.Value, scale);
            return;
        }

        var avgProp = item.GetType().GetProperty("AverageText");
        var avgText = avgProp?.GetValue(item)?.ToString();

        if (IsMissingScore(avgText))
        {
            badge.BackgroundColor = neutralColor;
            return;
        }

        badge.BackgroundColor = ResolveColorForText(avgText!, scale, neutralColor);
    }

    private static double? ExtractNumericAverage(object item)
    {
        string[] propNames = ["Average", "AverageScore", "AverageValue", "Score", "Value"];
        foreach (var name in propNames)
        {
            var prop = item.GetType().GetProperty(name);
            var raw = prop?.GetValue(item);
            if (raw is double d && !double.IsNaN(d) && !double.IsInfinity(d))
                return d;
            if (raw is float f && !float.IsNaN(f) && !float.IsInfinity(f))
                return f;
            if (raw is decimal dec)
                return (double)dec;
            if (raw is int i)
                return i;
        }

        var textProp = item.GetType().GetProperty("AverageText");
        var text = textProp?.GetValue(item)?.ToString();
        return TryParseScore(text);
    }

    private MauiColor ResolveColorForText(string text, GradingScaleType scale, MauiColor fallback)
    {
        var parsed = TryParseScore(text);
        if (parsed.HasValue)
            return _gradeColorProvider.GetMauiColor(parsed.Value, scale);

        var fromText = _gradeColorProvider.GetMauiColorFromText(text, scale);
        return fromText ?? fallback;
    }

    private static double? TryParseScore(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var normalized = text.Trim().Replace(',', '.');
        if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var val)
            && !double.IsNaN(val)
            && !double.IsInfinity(val))
        {
            return val;
        }

        return null;
    }

    private static bool IsMissingScore(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim() == "—";

    private GradingScaleType GetCurrentScale()
    {
        var rawScale = _state.Workspace?.Settings?.GradingScale;
        if (rawScale is not null)
        {
            int scaleInt = Convert.ToInt32(rawScale, CultureInfo.InvariantCulture);
            return scaleInt switch
            {
                5 => GradingScaleType.FivePoint,
                12 => GradingScaleType.TwelvePoint,
                _ => GradingScaleType.TenPoint
            };
        }

        var prop = _state.GetType().GetProperty("GradingScale")
                   ?? _state.GetType().GetProperty("CurrentScale")
                   ?? _state.GetType().GetProperty("Scale");

        var raw = prop?.GetValue(_state);
        if (raw is GradingScaleType scale)
            return scale;

        if (raw is int intScale && Enum.IsDefined(typeof(GradingScaleType), intScale))
            return (GradingScaleType)intScale;

        return GradingScaleType.TenPoint;
    }

    private void RefreshViewModel()
    {
        var refreshMethod = _viewModel.GetType().GetMethod("Refresh");
        if (refreshMethod is not null && refreshMethod.GetParameters().Length == 0)
        {
            refreshMethod.Invoke(_viewModel, null);
            return;
        }

        var stateRefresh = _state.GetType().GetMethod("Refresh");
        if (stateRefresh is not null && stateRefresh.GetParameters().Length == 0)
        {
            stateRefresh.Invoke(_state, null);
        }
    }

    private async void OnAddSubjectFabTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Image fab)
        {
            fab.Source = "fabpressed.png";
            await Task.Delay(120);
            fab.Source = "fabregular.png";
        }

        BuildNewSubjectTargetGrid();
        ApplyAddSubjectModalLocalization();

        if (_viewModel.OpenAddSubjectModalCommand.CanExecute(null))
            _viewModel.OpenAddSubjectModalCommand.Execute(null);
    }

    private void PopulateGoalGrid(
        Grid targetGrid,
        int? initialValue,
        Action<int?> onSelected,
        double rowHeight = 44)
    {
        targetGrid.ColumnDefinitions.Clear();
        for (int c = 0; c < 4; c++)
            targetGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        targetGrid.ColumnSpacing = 8;
        targetGrid.RowSpacing = 8;
        targetGrid.RowDefinitions.Clear();
        targetGrid.Children.Clear();

        var scale = GetCurrentScale();
        int maxScale = Math.Max(1, (int)scale);

        var values = new List<int?> { null };
        for (int i = 1; i <= maxScale; i++)
            values.Add(i);

        int rows = (int)Math.Ceiling(values.Count / 4.0);
        for (int r = 0; r < rows; r++)
            targetGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (int idx = 0; idx < values.Count; idx++)
        {
            int r = idx / 4;
            int c = idx % 4;
            int? val = values[idx];

            var btn = new Button
            {
                Text = val.HasValue ? val.Value.ToString(CultureInfo.CurrentCulture) : "—",
                MinimumHeightRequest = rowHeight,
                MinimumWidthRequest = 0,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                CornerRadius = 12,
                FontSize = 16,
                Padding = 0,
                Margin = 0,
                LineBreakMode = LineBreakMode.NoWrap,
                TextColor = MauiColor.FromArgb("#1C1B1F"),
                BackgroundColor = val.HasValue
                    ? _gradeColorProvider.GetMauiColor(val.Value, scale)
                    : MauiColor.FromArgb("#E2E0E5")
            };

            btn.Clicked += (_, _) => onSelected(val);

            Grid.SetRow(btn, r);
            Grid.SetColumn(btn, c);
            targetGrid.Children.Add(btn);
        }

        onSelected(initialValue);
    }

    private void BuildNewSubjectTargetGrid()
    {
        if (FindByName("NewSubjectTargetGrid") is not Grid targetGrid)
            return;

        PopulateGoalGrid(targetGrid, null, val =>
        {
            if (_viewModel.SelectNewSubjectTargetCommand.CanExecute(val))
                _viewModel.SelectNewSubjectTargetCommand.Execute(val);

            UpdateNewSubjectTargetBadge(val);
        });
    }

    private void UpdateNewSubjectTargetBadge(int? selectedGoal)
    {
        var scale = GetCurrentScale();
        if (FindByName("NewSubjectTargetValueLabel") is Label label)
            label.Text = selectedGoal.HasValue ? selectedGoal.Value.ToString(CultureInfo.CurrentCulture) : "—";

        if (FindByName("NewSubjectTargetBadge") is Border badge)
        {
            badge.BackgroundColor = selectedGoal.HasValue
                ? _gradeColorProvider.GetMauiColor(selectedGoal.Value, scale)
                : MauiColor.FromArgb("#E2E0E5");
        }
    }

    private void ApplyAddSubjectModalLocalization()
    {
        var lang = _state.Workspace?.Settings?.Language.ToString().ToLowerInvariant() ?? "ru";
        bool isEn = lang.Contains("en");
        bool isBe = lang.Contains("be") || lang.Contains("bel");

        if (FindByName("AddSubjectTitleLabel") is Label title)
            title.Text = isEn ? "Add subject" : isBe ? "Дадаць прадмет" : "Добавить предмет";

        if (FindByName("NewSubjectNameEntry") is Entry nameEntry)
            nameEntry.Placeholder = isEn ? "Subject name" : isBe ? "Назва прадмета" : "Название предмета";

        if (FindByName("NewSubjectTeacherEntry") is Entry teacherEntry)
            teacherEntry.Placeholder = isEn ? "Teacher (optional)" : isBe ? "Выкладчык (неабавязкова)" : "Преподаватель (необязательно)";

        if (FindByName("AddSubjectGoalLabel") is Label goalLabel)
            goalLabel.Text = isEn ? "Set goal:" : isBe ? "Паставіць мэту:" : "Поставить цель:";

        if (FindByName("SaveNewSubjectButton") is Button saveBtn)
            saveBtn.Text = isEn ? "Save" : isBe ? "Захаваць" : "Сохранить";
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new SettingsPage(_state));
    }

    private async void OnArchiveClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new ArchivePage(_state));
    }

    private async void OnStatisticsClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new StatisticsPage(_state));
    }

    private async void OnSubjectTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not SubjectCardItem card)
            return;

        if (_viewModel.IsSelectionMode)
        {
            card.IsSelected = !card.IsSelected;
            return;
        }

        await Navigation.PushAsync(new SubjectDetailPage(_state, card.Subject));
    }

    private void OnArchiveSwipeInvoked(object? sender, EventArgs e)
    {
        if (sender is not SwipeItem swipeItem)
            return;

        var cardItem = swipeItem.BindingContext;
        if (cardItem is null)
            return;

        if (BindingContext is not null)
        {
            var cmdProp = BindingContext.GetType().GetProperty("ArchiveSubjectCommand");
            if (cmdProp?.GetValue(BindingContext) is ICommand cmd && cmd.CanExecute(cardItem))
                cmd.Execute(cardItem);
        }

        if (swipeItem.Parent is SwipeItems swipeItems && swipeItems.Parent is SwipeView swipeView)
            swipeView.Close();
    }

    private void OnDeleteSwipeInvoked(object? sender, EventArgs e)
    {
        if (sender is not SwipeItem swipeItem)
            return;

        var cardItem = swipeItem.BindingContext;
        if (cardItem is null)
            return;

        _pendingDeleteSubject = cardItem;

        var nameProp = cardItem.GetType().GetProperty("Name")
                       ?? cardItem.GetType().GetProperty("Title");
        DeleteSubjectNameLabel.Text = nameProp?.GetValue(cardItem)?.ToString() ?? string.Empty;
        ApplyMainModalsLocalization();
        DeleteSubjectModalOverlay.IsVisible = true;

        if (swipeItem.Parent is SwipeItems swipeItems && swipeItems.Parent is SwipeView swipeView)
            swipeView.Close();
    }

    private void OnConfirmDeleteSubjectClicked(object? sender, EventArgs e)
    {
        if (_pendingDeleteSubject is not null && BindingContext is not null)
        {
            var cmdProp = BindingContext.GetType().GetProperty("DeleteSubjectCommand");
            if (cmdProp?.GetValue(BindingContext) is ICommand cmd && cmd.CanExecute(_pendingDeleteSubject))
                cmd.Execute(_pendingDeleteSubject);
        }

        _pendingDeleteSubject = null;
        DeleteSubjectModalOverlay.IsVisible = false;
    }

    private void OnCancelDeleteSubjectTapped(object? sender, TappedEventArgs e)
    {
        _pendingDeleteSubject = null;
        DeleteSubjectModalOverlay.IsVisible = false;
    }

    private void OnCancelDeleteSubjectClicked(object? sender, EventArgs e)
    {
        _pendingDeleteSubject = null;
        DeleteSubjectModalOverlay.IsVisible = false;
    }

    private void OnGoalCardTapped(object? sender, TappedEventArgs e)
    {
        _draftMainGoal = _state.OverallGoal.HasValue
            ? (int)Math.Round(_state.OverallGoal.Value, MidpointRounding.AwayFromZero)
            : null;

        BuildMainGoalPresetGrid();
        UpdateMainGoalPreview();
        ApplyMainModalsLocalization();
        GoalModalOverlay.IsVisible = true;
    }

    private void OnCloseGoalModalTapped(object? sender, TappedEventArgs e)
    {
        GoalModalOverlay.IsVisible = false;
    }

    private void BuildMainGoalPresetGrid()
    {
        PopulateGoalGrid(MainGoalPresetGrid, _draftMainGoal, val =>
        {
            _draftMainGoal = val;
            UpdateMainGoalPreview();
        }, rowHeight: 40);
    }

    private void UpdateMainGoalPreview()
    {
        var scale = GetCurrentScale();
        if (_draftMainGoal.HasValue)
        {
            MainGoalPreviewLabel.Text = _draftMainGoal.Value.ToString(CultureInfo.CurrentCulture);
            MainGoalPreviewBadge.BackgroundColor = _gradeColorProvider.GetMauiColor(_draftMainGoal.Value, scale);
        }
        else
        {
            MainGoalPreviewLabel.Text = "—";
            MainGoalPreviewBadge.BackgroundColor = MauiColor.FromArgb("#E2E0E5");
        }
    }

    private void OnSaveMainGoalClicked(object? sender, EventArgs e)
    {
        _state.OverallGoal = _draftMainGoal;
        _state.Save();
        RefreshViewModel();
        ApplyPaletteColors();
        GoalModalOverlay.IsVisible = false;
    }

    private static PropertyInfo? FindDeadlineDateProperty(object? obj)
    {
        if (obj is null)
            return null;

        string[] preferredNames =
        [
            "DeadlineDate", "Deadline", "TargetDate", "EndDate",
            "SemesterEndDate", "FinishDate", "DueDate", "TermEndDate"
        ];

        var type = obj.GetType();
        foreach (var name in preferredNames)
        {
            var prop = type.GetProperty(name);
            if (prop is not null && (prop.PropertyType == typeof(DateTime) || prop.PropertyType == typeof(DateTime?)))
                return prop;
        }

        return type.GetProperties()
            .FirstOrDefault(p =>
                (p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?)) &&
                (p.Name.Contains("Dead", StringComparison.OrdinalIgnoreCase)
                 || p.Name.Contains("Date", StringComparison.OrdinalIgnoreCase)
                 || p.Name.Contains("End", StringComparison.OrdinalIgnoreCase)
                 || p.Name.Contains("Due", StringComparison.OrdinalIgnoreCase)));
    }

    private DateTime? GetDeadlineDate()
    {
        if (_savedDeadlineDate.HasValue)
            return _savedDeadlineDate.Value;

        object?[] targets = [_state.Workspace?.Settings, _state.Workspace, _state, _viewModel];
        foreach (var target in targets)
        {
            var prop = FindDeadlineDateProperty(target);
            if (prop is null)
                continue;

            var val = prop.GetValue(target);
            if (val is DateTime dt && dt != DateTime.MinValue)
                return dt.Date;
        }

        var remProp = _state.GetType().GetProperty("RemainingDays");
        if (remProp?.GetValue(_state) is int days && days >= 0)
            return DateTime.Today.AddDays(days);

        return null;
    }

    private void SetDeadlineDate(DateTime? date)
    {
        _savedDeadlineDate = date?.Date;

        object?[] targets = [_state.Workspace?.Settings, _state.Workspace, _state, _viewModel];
        foreach (var target in targets)
        {
            if (target is null)
                continue;

            var prop = FindDeadlineDateProperty(target);
            if (prop is not null && prop.CanWrite)
            {
                if (prop.PropertyType == typeof(DateTime?))
                    prop.SetValue(target, date?.Date);
                else if (prop.PropertyType == typeof(DateTime))
                    prop.SetValue(target, date?.Date ?? DateTime.MinValue);
            }

            var setMethod = target.GetType().GetMethod("SetDeadline")
                            ?? target.GetType().GetMethod("SetDeadlineDate");
            if (setMethod is not null && setMethod.GetParameters().Length == 1)
            {
                setMethod.Invoke(target, [date?.Date]);
            }
        }

        var daysTextProp = _viewModel.GetType().GetProperty("DaysText");
        if (daysTextProp is not null && daysTextProp.CanWrite)
        {
            string text = date.HasValue
                ? Math.Max(0, (date.Value.Date - DateTime.Today).Days).ToString(CultureInfo.CurrentCulture)
                : "—";
            daysTextProp.SetValue(_viewModel, text);
        }
    }

    private void UpdateDeadlineCardVisuals()
    {
        if (FindByName("RemainingDaysValueLabel") is not Label daysLabel)
            return;

        DateTime? effectiveDate = GetDeadlineDate();

        if (!effectiveDate.HasValue && !IsMissingScore(daysLabel.Text))
            return;

        string displayText = effectiveDate.HasValue
            ? Math.Max(0, (effectiveDate.Value.Date - DateTime.Today).Days).ToString(CultureInfo.CurrentCulture)
            : "—";

        bool hasDays = !IsMissingScore(displayText);

        daysLabel.RemoveBinding(Label.TextProperty);
        daysLabel.Text = displayText;
        daysLabel.IsVisible = hasDays;

        if (daysLabel.Parent is Layout parentLayout)
        {
            foreach (var child in parentLayout.Children)
            {
                if (child is Image placeholderImg)
                    placeholderImg.IsVisible = !hasDays;
            }
        }
    }

    private void OnDeadlineCardTapped(object? sender, TappedEventArgs e)
    {
        var currentDate = GetDeadlineDate() ?? DateTime.Today;
        var minDate = DeadlineDatePicker.MinimumDate ?? DateTime.MinValue;
        DeadlineDatePicker.Date = currentDate < minDate ? minDate : currentDate;

        ApplyMainModalsLocalization();
        DeadlineModalOverlay.IsVisible = true;
    }

    private void OnCloseDeadlineModalTapped(object? sender, TappedEventArgs e)
    {
        DeadlineModalOverlay.IsVisible = false;
    }

    private void OnSaveDeadlineClicked(object? sender, EventArgs e)
    {
        var selectedDate = (DeadlineDatePicker.Date ?? DateTime.Today).Date;
        SetDeadlineDate(selectedDate);
        _state.Save();
        RefreshViewModel();
        ApplyPaletteColors();
        DeadlineModalOverlay.IsVisible = false;
    }

    private void OnClearDeadlineClicked(object? sender, EventArgs e)
    {
        SetDeadlineDate(null);
        _state.Save();
        RefreshViewModel();
        ApplyPaletteColors();
        DeadlineModalOverlay.IsVisible = false;
    }

    private void ApplyMainModalsLocalization()
    {
        var lang = _state.Workspace?.Settings?.Language.ToString().ToLowerInvariant() ?? "ru";
        bool isEn = lang.Contains("en");
        bool isBe = lang.Contains("be") || lang.Contains("bel");

        if (FindByName("DeleteSubjectTitleLabel") is Label delTitle)
            delTitle.Text = isEn ? "Delete subject?" : isBe ? "Выдаліць прадмет?" : "Удалить предмет?";

        if (FindByName("CancelDeleteSubjectButton") is Button cancelDelBtn)
            cancelDelBtn.Text = isEn ? "Cancel" : isBe ? "Адмена" : "Отмена";

        if (FindByName("ConfirmDeleteSubjectButton") is Button confirmDelBtn)
            confirmDelBtn.Text = isEn ? "Delete" : isBe ? "Выдаліць" : "Удалить";

        if (FindByName("GoalModalTitleLabel") is Label goalTitle)
            goalTitle.Text = isEn ? "Set goal" : isBe ? "Паставіць мэту" : "Установить цель";

        if (FindByName("GoalModalSubtitleLabel") is Label goalSub)
            goalSub.Text = isEn ? "Goal:" : isBe ? "Мэта:" : "Цель:";

        if (FindByName("SaveMainGoalButton") is Button saveGoalBtn)
            saveGoalBtn.Text = isEn ? "Save" : isBe ? "Захаваць" : "Сохранить";

        if (FindByName("DeadlineModalTitleLabel") is Label dlTitle)
            dlTitle.Text = isEn ? "Deadline" : isBe ? "Дэдлайн" : "Дедлайн";

        if (FindByName("ClearDeadlineButton") is Button clearDlBtn)
            clearDlBtn.Text = isEn ? "Clear" : isBe ? "Скінуць" : "Сбросить";

        if (FindByName("SaveDeadlineButton") is Button saveDlBtn)
            saveDlBtn.Text = isEn ? "Save" : isBe ? "Захаваць" : "Сохранить";
    }
}