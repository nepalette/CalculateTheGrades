using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace StudyProgress.AndroidApp.Views;

public partial class SubjectDetailPage : ContentPage
{
    private readonly AppStateService _state;
    private readonly SubjectItem _subject;
    private readonly SubjectDetailViewModel _viewModel;
    private readonly GradePaletteService _paletteService = new();
    private readonly MauiGradeColorProvider _gradeColorProvider;
    private int? _draftTargetGrade;

    public SubjectDetailPage(AppStateService state, SubjectItem subject)
    {
        InitializeComponent();
        _state = state;
        _subject = subject;
        _gradeColorProvider = new MauiGradeColorProvider(_paletteService);
        _viewModel = new SubjectDetailViewModel(state, subject);
        BindingContext = _viewModel;

        SubjectTrendChartView.Drawable = new SubjectScoreTrendDrawable(_gradeColorProvider, GetCurrentScale, GetOrderedScores);
        GradesCountChartView.Drawable = new SubjectGradeDistributionDrawable(_gradeColorProvider, GetCurrentScale, GetOrderedScores);

        ApplyLocalization();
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
        RefreshSummaryMetrics();
        RefreshGradesFrame();
        SubjectTrendChartView.Invalidate();
        GradesCountChartView.Invalidate();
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

        if (FindByName("AvgLabelText") is Label avgLbl)
            avgLbl.Text = isEn ? "Avg. score" : isBe ? "Сяр. бал" : "Ср. балл";

        if (FindByName("RoundedGradeLabelText") is Label roundLbl)
            roundLbl.Text = isEn ? "Grade" : isBe ? "Адзнака" : "Оценка";

        if (FindByName("TargetLabelText") is Label targetLbl)
            targetLbl.Text = isEn ? "Goal" : isBe ? "Мэта" : "Цель";

        if (FindByName("DeltaLabelText") is Label deltaLbl)
            deltaLbl.Text = isEn ? "Result" : isBe ? "Вынік" : "Результат";

        if (FindByName("MyGradesSectionLabel") is Label myGradesLbl)
            myGradesLbl.Text = isEn ? "My grades" : isBe ? "Мае адзнакі" : "Мои оценки";

        if (FindByName("TrendSectionLabel") is Label trendLbl)
            trendLbl.Text = isEn ? "Progress dynamics" : isBe ? "Дынаміка паспяховасці" : "Динамика успеваемости";

        if (FindByName("GradesCountSectionLabel") is Label countLbl)
            countLbl.Text = isEn ? "Grades count" : isBe ? "Колькасць адзнак" : "Количество оценок";

        if (FindByName("EditModalTitleLabel") is Label editTitle)
            editTitle.Text = isEn ? "Edit subject" : isBe ? "Рэдагаваць прадмет" : "Редактировать предмет";

        EditSubjectNameEntry.Placeholder = isEn ? "Subject name" : isBe ? "Назва прадмета" : "Название предмета";
        EditTeacherNameEntry.Placeholder = isEn ? "Teacher" : isBe ? "Выкладчык" : "Преподаватель";

        if (FindByName("SetGoalLabel") is Label setGoalLbl)
            setGoalLbl.Text = isEn ? "Set goal:" : isBe ? "Паставіць мэту:" : "Установить цель:";

        if (FindByName("SaveEditedSubjectButton") is Button saveBtn)
            saveBtn.Text = isEn ? "Save" : isBe ? "Захаваць" : "Сохранить";

        if (FindByName("DeleteModalTitleLabel") is Label delTitle)
            delTitle.Text = isEn ? "Delete subject?" : isBe ? "Выдаліць прадмет?" : "Удалить предмет?";

        if (FindByName("ConfirmDeleteButton") is Button delBtn)
            delBtn.Text = isEn ? "Delete" : isBe ? "Выдаліць" : "Удалить";

        if (FindByName("CancelDeleteButton") is Button cancelBtn)
            cancelBtn.Text = isEn ? "Cancel" : isBe ? "Скасаваць" : "Отмена";
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnArchiveSubjectClicked(object? sender, EventArgs e)
    {
        MoveSubjectToArchive();
        _state.Save();
        await Navigation.PopAsync();
    }

    private void MoveSubjectToArchive()
    {
        SetBooleanFlag(_subject, "IsArchived", true);
        SetBooleanFlag(_subject, "Archived", true);

        if (_state.Workspace is not null)
        {
            var archivedSemester = _state.Manager.ArchiveCurrentSemester(
                _subject.Name ?? "Предмет",
                [_subject],
                _state.Workspace.Settings,
                _subject.TargetGrade);

            if (_state.Workspace.ArchivedSemesters is IList archivedSemestersList)
            {
                archivedSemestersList.Insert(0, archivedSemester);
            }

            if (_state.Workspace.ActiveSubjects is IList activeSubjectsList && activeSubjectsList.Contains(_subject))
            {
                activeSubjectsList.Remove(_subject);
            }
        }

        object?[] containers = [_state, _state.Workspace, _viewModel];
        string[] archiveCollectionNames =
        [
            "ArchivedSubjects",
            "ArchiveSubjects",
            "Archived",
            "Archive"
        ];
        string[] activeCollectionNames =
        [
            "Subjects",
            "ActiveSubjects"
        ];

        foreach (var container in containers)
        {
            if (container is null)
                continue;

            foreach (var archivePropName in archiveCollectionNames)
            {
                var prop = container.GetType().GetProperty(archivePropName);
                if (prop?.GetValue(container) is IList archivedList && !archivedList.Contains(_subject))
                {
                    archivedList.Add(_subject);
                }
            }

            foreach (var activePropName in activeCollectionNames)
            {
                var prop = container.GetType().GetProperty(activePropName);
                if (prop?.GetValue(container) is IList activeList && activeList.Contains(_subject))
                {
                    activeList.Remove(_subject);
                }
            }
        }
    }

    private static void SetBooleanFlag(object target, string propertyName, bool value)
    {
        var prop = target.GetType().GetProperty(propertyName);
        if (prop is not null && prop.CanWrite && prop.PropertyType == typeof(bool))
        {
            prop.SetValue(target, value);
        }
    }

    private void OnDeleteSubjectClicked(object? sender, EventArgs e)
    {
        DeleteSubjectNameLabel.Text = _subject.Name ?? string.Empty;
        DeleteSubjectModalOverlay.IsVisible = true;
    }

    private void OnCancelDeleteSubjectTapped(object? sender, TappedEventArgs e)
    {
        DeleteSubjectModalOverlay.IsVisible = false;
    }

    private void OnCancelDeleteSubjectClicked(object? sender, EventArgs e)
    {
        DeleteSubjectModalOverlay.IsVisible = false;
    }

    private async void OnConfirmDeleteSubjectClicked(object? sender, EventArgs e)
    {
        DeleteSubjectModalOverlay.IsVisible = false;

        object?[] containers = [_state, _state.Workspace, _viewModel];
        string[] collectionNames =
        [
            "Subjects",
            "ActiveSubjects",
            "ArchivedSubjects",
            "ArchiveSubjects",
            "Archived",
            "Archive"
        ];

        foreach (var container in containers)
        {
            if (container is null)
                continue;

            foreach (var name in collectionNames)
            {
                var prop = container.GetType().GetProperty(name);
                if (prop?.GetValue(container) is IList list && list.Contains(_subject))
                {
                    list.Remove(_subject);
                }
            }
        }

        _state.Save();
        await Navigation.PopAsync();
    }

    private void OnEditSubjectClicked(object? sender, EventArgs e)
    {
        EditSubjectNameEntry.Text = _subject.Name ?? string.Empty;
        EditTeacherNameEntry.Text = GetTeacherName();

        _draftTargetGrade = _subject.TargetGrade.HasValue
            ? (int)Math.Round(_subject.TargetGrade.Value, MidpointRounding.AwayFromZero)
            : null;

        BuildGoalPresetGrid();
        UpdateGoalPreview();
        EditSubjectModalOverlay.IsVisible = true;
    }

    private void OnCloseEditModalTapped(object? sender, TappedEventArgs e)
    {
        EditSubjectModalOverlay.IsVisible = false;
    }

    private void BuildGoalPresetGrid()
    {
        GoalPresetGrid.ColumnDefinitions.Clear();
        for (int c = 0; c < 4; c++)
            GoalPresetGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        GoalPresetGrid.ColumnSpacing = 8;
        GoalPresetGrid.RowSpacing = 8;
        GoalPresetGrid.RowDefinitions.Clear();
        GoalPresetGrid.Children.Clear();

        int maxScale = Math.Max(1, (int)GetCurrentScale());
        var values = new List<int?> { null };
        for (int i = 1; i <= maxScale; i++)
            values.Add(i);

        int rows = (int)Math.Ceiling(values.Count / 4.0);
        for (int r = 0; r < rows; r++)
            GoalPresetGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        var scale = GetCurrentScale();

        for (int idx = 0; idx < values.Count; idx++)
        {
            int r = idx / 4;
            int c = idx % 4;
            int? val = values[idx];

            var btn = new Button
            {
                Text = val.HasValue ? val.Value.ToString(CultureInfo.CurrentCulture) : "—",
                MinimumHeightRequest = 40,
                MinimumWidthRequest = 0,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                CornerRadius = 10,
                FontSize = 15,
                Padding = 0,
                Margin = 0,
                LineBreakMode = LineBreakMode.NoWrap,
                TextColor = MauiColor.FromArgb("#1C1B1F"),
                BackgroundColor = val.HasValue
                    ? _gradeColorProvider.GetMauiColor(val.Value, scale)
                    : MauiColor.FromArgb("#E2E0E5")
            };

            btn.Clicked += (_, _) =>
            {
                _draftTargetGrade = val;
                UpdateGoalPreview();
            };

            Grid.SetRow(btn, r);
            Grid.SetColumn(btn, c);
            GoalPresetGrid.Children.Add(btn);
        }
    }

    private void UpdateGoalPreview()
    {
        var scale = GetCurrentScale();
        if (_draftTargetGrade.HasValue)
        {
            SelectedGoalPreviewLabel.Text = _draftTargetGrade.Value.ToString(CultureInfo.CurrentCulture);
            SelectedGoalPreviewBadge.BackgroundColor = _gradeColorProvider.GetMauiColor(_draftTargetGrade.Value, scale);
        }
        else
        {
            SelectedGoalPreviewLabel.Text = "—";
            SelectedGoalPreviewBadge.BackgroundColor = MauiColor.FromArgb("#E2E0E5");
        }
    }

    private void OnSaveEditedSubjectClicked(object? sender, EventArgs e)
    {
        var newName = EditSubjectNameEntry.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(newName))
            _subject.Name = newName;

        SetTeacherName(EditTeacherNameEntry.Text?.Trim() ?? string.Empty);

        _subject.TargetGrade = _draftTargetGrade;
        _state.Save();
        RefreshAllViews();
        EditSubjectModalOverlay.IsVisible = false;
    }

    private async void OnMyGradesCardTapped(object? sender, TappedEventArgs e)
    {
        var page = new MyGradesPage(_state, _subject);
        if (Navigation is not null)
        {
            await Navigation.PushAsync(page);
        }
        else if (Shell.Current is not null)
        {
            await Shell.Current.Navigation.PushAsync(page);
        }
    }

    private async void OnFabTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Image fabImage)
        {
            fabImage.Source = "fab2pressed.png";
            await Task.Delay(120);
            fabImage.Source = "fab2default.png";
        }
    }

    private void RefreshSummaryMetrics()
    {
        SubjectTitleLabel.Text = _subject.Name ?? string.Empty;
        TeacherNameLabel.Text = GetTeacherName();

        var settings = _state.Workspace?.Settings;
        var scale = GetCurrentScale();
        double? avg = settings is not null
            ? _state.Calculator.CalculateSubjectAverage(_subject, settings)
            : null;

        AverageValueLabel.TextColor = avg.HasValue
            ? _gradeColorProvider.GetMauiColor(avg.Value, scale)
            : MauiColor.FromArgb("#1C1B1F");

        if (avg.HasValue)
        {
            int rounded = Math.Clamp(
                (int)Math.Round(avg.Value, 0, MidpointRounding.AwayFromZero),
                1,
                Math.Max(1, (int)scale));
            RoundedGradeLabel.Text = rounded.ToString(CultureInfo.CurrentCulture);
            RoundedGradeLabel.TextColor = _gradeColorProvider.GetMauiColor(rounded, scale);
        }
        else
        {
            RoundedGradeLabel.Text = "—";
            RoundedGradeLabel.TextColor = MauiColor.FromArgb("#79747E");
        }

        TargetValueLabel.TextColor = _subject.TargetGrade.HasValue
            ? _gradeColorProvider.GetMauiColor(_subject.TargetGrade.Value, scale)
            : MauiColor.FromArgb("#79747E");

        if (avg.HasValue && _subject.TargetGrade.HasValue && settings is not null)
        {
            double delta = avg.Value - _subject.TargetGrade.Value;
            string sign = delta > 0 ? "+" : string.Empty;
            string fmt = settings.DecimalPlaces == DecimalPlacesMode.Two ? "0.00" : "0.0";
            DeltaValueLabel.Text = sign + delta.ToString(fmt, CultureInfo.CurrentCulture);
            DeltaValueLabel.TextColor = delta >= 0
                ? MauiColor.FromArgb("#72C793")
                : MauiColor.FromArgb("#FF9C9C");
        }
        else
        {
            DeltaValueLabel.Text = "—";
            DeltaValueLabel.TextColor = MauiColor.FromArgb("#79747E");
        }
    }

    public void RefreshGradesFrame()
    {
        if (GradesGridLayout is null)
            return;

        GradesGridLayout.RowDefinitions.Clear();
        GradesGridLayout.ColumnDefinitions.Clear();
        GradesGridLayout.Children.Clear();

        const int maxRows = 3;
        const int columns = 7;
        const int maxSlots = maxRows * columns;

        for (int c = 0; c < columns; c++)
            GradesGridLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        var grades = _subject.Grades ?? [];
        var entries = grades.Take(maxSlots - 1).ToList();
        int totalCells = entries.Count + 1;
        int rowsNeeded = Math.Clamp((int)Math.Ceiling(totalCells / (double)columns), 1, maxRows);

        for (int r = 0; r < rowsNeeded; r++)
            GradesGridLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        var scale = GetCurrentScale();
        var decimals = _state.Workspace?.Settings?.DecimalPlaces ?? DecimalPlacesMode.One;

        for (int i = 0; i < entries.Count; i++)
        {
            int row = i / columns;
            int col = i % columns;
            double val = entries[i].Value;

            var tile = new Border
            {
                HeightRequest = 40,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                BackgroundColor = _gradeColorProvider.GetMauiColor(val, scale),
                Content = new Label
                {
                    Text = _state.Calculator.FormatGrade(val, decimals),
                    FontSize = 15,
                    TextColor = MauiColor.FromArgb("#1C1B1F"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };

            Grid.SetRow(tile, row);
            Grid.SetColumn(tile, col);
            GradesGridLayout.Children.Add(tile);
        }

        int addRow = entries.Count / columns;
        int addCol = entries.Count % columns;

        var addIcon = new Image
        {
            Source = "iconaddgrade.png",
            WidthRequest = 40,
            HeightRequest = 40,
            Aspect = Aspect.AspectFit,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        Grid.SetRow(addIcon, addRow);
        Grid.SetColumn(addIcon, addCol);
        GradesGridLayout.Children.Add(addIcon);
    }

    private string GetTeacherName()
    {
        var prop = _subject.GetType().GetProperty("Teacher")
                   ?? _subject.GetType().GetProperty("TeacherName")
                   ?? _subject.GetType().GetProperty("Instructor");
        return prop?.GetValue(_subject)?.ToString() ?? string.Empty;
    }

    private void SetTeacherName(string value)
    {
        var prop = _subject.GetType().GetProperty("Teacher")
                   ?? _subject.GetType().GetProperty("TeacherName")
                   ?? _subject.GetType().GetProperty("Instructor");
        if (prop is not null && prop.CanWrite)
            prop.SetValue(_subject, value);
    }

    private IReadOnlyList<double> GetOrderedScores() =>
        (_subject.Grades ?? [])
            .OrderBy(g => g.Date)
            .Select(g => g.Value)
            .ToList();

    private GradingScaleType GetCurrentScale()
    {
        var rawScale = _state.Workspace?.Settings?.GradingScale;
        if (rawScale is null)
            return GradingScaleType.TenPoint;

        return Convert.ToInt32(rawScale, CultureInfo.InvariantCulture) switch
        {
            5 => GradingScaleType.FivePoint,
            12 => GradingScaleType.TwelvePoint,
            _ => GradingScaleType.TenPoint
        };
    }

    private sealed class SubjectScoreTrendDrawable : IDrawable
    {
        private readonly MauiGradeColorProvider _colorProvider;
        private readonly Func<GradingScaleType> _getScale;
        private readonly Func<IReadOnlyList<double>> _getScores;

        public SubjectScoreTrendDrawable(
            MauiGradeColorProvider colorProvider,
            Func<GradingScaleType> getScale,
            Func<IReadOnlyList<double>> getScores)
        {
            _colorProvider = colorProvider;
            _getScale = getScale;
            _getScores = getScores;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var scores = _getScores();
            if (scores.Count == 0 || dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
                return;

            var scale = _getScale();
            double maxScore = Math.Max(1.0, (int)scale);

            float padX = 12f;
            float padY = 14f;
            float w = Math.Max(1f, dirtyRect.Width - padX * 2);
            float h = Math.Max(1f, dirtyRect.Height - padY * 2);

            PointF? prevPt = null;
            double? prevVal = null;

            for (int i = 0; i < scores.Count; i++)
            {
                float x = scores.Count == 1
                    ? padX + w / 2f
                    : padX + w * i / (scores.Count - 1);

                double clamped = Math.Clamp(scores[i], 0, maxScore);
                float y = padY + h * (float)(1.0 - clamped / maxScore);
                var pt = new PointF(x, y);

                if (prevPt.HasValue)
                {
                    canvas.StrokeColor = _colorProvider.GetMauiColor(prevVal, scale);
                    canvas.StrokeSize = 3f;
                    canvas.DrawLine(prevPt.Value.X, prevPt.Value.Y, pt.X, pt.Y);
                }

                canvas.FillColor = _colorProvider.GetMauiColor(scores[i], scale);
                canvas.FillCircle(pt.X, pt.Y, 5.5f);

                prevPt = pt;
                prevVal = scores[i];
            }
        }
    }

    private sealed class SubjectGradeDistributionDrawable : IDrawable
    {
        private readonly MauiGradeColorProvider _colorProvider;
        private readonly Func<GradingScaleType> _getScale;
        private readonly Func<IReadOnlyList<double>> _getScores;

        public SubjectGradeDistributionDrawable(
            MauiGradeColorProvider colorProvider,
            Func<GradingScaleType> getScale,
            Func<IReadOnlyList<double>> getScores)
        {
            _colorProvider = colorProvider;
            _getScale = getScale;
            _getScores = getScores;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var scores = _getScores();
            if (scores.Count == 0 || dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
                return;

            var scale = _getScale();
            int maxGrade = Math.Max(1, (int)scale);
            var counts = new int[maxGrade];

            foreach (var s in scores)
            {
                int rounded = (int)Math.Round(s, 0, MidpointRounding.AwayFromZero);
                int idx = Math.Clamp(rounded, 1, maxGrade) - 1;
                counts[idx]++;
            }

            int maxCount = Math.Max(1, counts.Max());
            float padX = 12f;
            float padY = 14f;
            float w = Math.Max(1f, dirtyRect.Width - padX * 2);
            float h = Math.Max(1f, dirtyRect.Height - padY * 2);

            float slotW = w / maxGrade;
            float barW = Math.Max(6f, Math.Min(28f, slotW * 0.58f));

            for (int i = 0; i < maxGrade; i++)
            {
                float ratio = counts[i] / (float)maxCount;
                float barH = h * ratio;
                float x = padX + slotW * i + (slotW - barW) / 2f;
                float y = padY + h - barH;

                canvas.FillColor = _colorProvider.GetMauiColor(i + 1, scale);
                canvas.FillRoundedRectangle(x, y, barW, Math.Max(3f, barH), 5f);
            }
        }
    }
}