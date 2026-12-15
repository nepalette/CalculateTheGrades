using System.ComponentModel;
using System.Globalization;
using StudyProgress.AndroidApp.Services;
using StudyProgress.AndroidApp.ViewModels;

namespace StudyProgress.AndroidApp.Views;

public partial class StatisticsPage : ContentPage
{
    private readonly AppStateService _state;
    private readonly StatisticsViewModel _viewModel;
    private readonly TrendChartDrawable _trendDrawable;
    private readonly SubjectsBarChartDrawable _subjectsDrawable;

    public StatisticsPage(AppStateService state)
    {
        InitializeComponent();
        _state = state;
        _viewModel = new StatisticsViewModel(state);
        BindingContext = _viewModel;

        _trendDrawable = new TrendChartDrawable(_viewModel, GetCurrentLanguageCode);
        _subjectsDrawable = new SubjectsBarChartDrawable(_viewModel, GetCurrentLanguageCode);

        TrendChartView.Drawable = _trendDrawable;
        SubjectsChartView.Drawable = _subjectsDrawable;

        ApplyLocalization();
    }

    private async void OnFabTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Image fabImage)
        {
            var previousSource = fabImage.Source;
            fabImage.Source = "fab2pressed.png";
            await Task.Delay(120);
            fabImage.Source = previousSource;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _state.StateChanged -= OnStateChanged;
        _state.StateChanged += OnStateChanged;
        _state.Localization.PropertyChanged -= OnLocalizationChanged;
        _state.Localization.PropertyChanged += OnLocalizationChanged;

        RefreshAll();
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
        MainThread.BeginInvokeOnMainThread(RefreshAll);
    }

    private void RefreshAll()
    {
        ApplyLocalization();
        RefreshCharts();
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

        PageTitleLabel.Text = isEn ? "Statistics" : isBe ? "Статыстыка" : "Статистика";
        AvgMetricLabel.Text = isEn ? "Avg. score" : isBe ? "Сяр. бал" : "Ср. балл";
        GoalMetricLabel.Text = isEn ? "Goal" : isBe ? "Мэта" : "Цель";
        ResultMetricLabel.Text = isEn ? "Result" : isBe ? "Вынік" : "Результат";

        TrendSectionLabel.Text = isEn ? "Progress dynamics" : isBe ? "Дынаміка паспяховасці" : "Динамика успеваемости";
        SubjectsSectionLabel.Text = isEn ? "Performance by subject" : isBe ? "Паспяховасць па прадметах" : "Успеваемость по предметам";
    }

    private void RefreshCharts()
    {
        _viewModel.Refresh();
        TrendChartView.Invalidate();
        SubjectsChartView.Invalidate();
    }

    private async void OnBackClicked(object? sender, EventArgs e) =>
        await Navigation.PopAsync();

    private async void OnAssistantClicked(object? sender, TappedEventArgs e) =>
        await Navigation.PushAsync(new AssistantPage(_state));

    private sealed class TrendChartDrawable(StatisticsViewModel vm, Func<string> getLang) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float leftPad = 26f;
            float rightPad = 12f;
            float topPad = 12f;
            float bottomPad = 22f;

            float plotWidth = Math.Max(10f, dirtyRect.Width - leftPad - rightPad);
            float plotHeight = Math.Max(10f, dirtyRect.Height - topPad - bottomPad);

            double maxVal = Math.Max(1.0, vm.MaxScaleValue);

            canvas.FontSize = 11f;
            canvas.FontColor = Colors.Gray;

            double[] ticks = [maxVal, maxVal / 2.0, 1.0];
            foreach (double t in ticks.Distinct())
            {
                float ratio = (float)Math.Clamp(t / maxVal, 0, 1);
                float y = topPad + plotHeight * (1f - ratio);
                canvas.DrawString(
                    t.ToString("0.#", CultureInfo.InvariantCulture),
                    2f,
                    y - 7f,
                    20f,
                    16f,
                    HorizontalAlignment.Right,
                    VerticalAlignment.Center);
            }

            if (vm.OverallAverageNumeric.HasValue)
            {
                float avgRatio = (float)Math.Clamp(vm.OverallAverageNumeric.Value / maxVal, 0, 1);
                float avgY = topPad + plotHeight * (1f - avgRatio);

                canvas.SaveState();
                canvas.StrokeColor = Color.FromArgb("#B8BCC4");
                canvas.StrokeSize = 1.5f;
                canvas.StrokeDashPattern = [5f, 5f];
                canvas.DrawLine(leftPad, avgY, leftPad + plotWidth, avgY);
                canvas.RestoreState();
            }

            var points = vm.ProgressSeries;
            if (points.Count == 0)
            {
                string lang = getLang();
                string emptyText = lang == "en"
                    ? "No grades to show dynamics"
                    : lang == "be"
                        ? "Няма адзнак для пабудовы дынамікі"
                        : "Нет оценок для построения динамики";

                canvas.FontSize = 13f;
                canvas.FontColor = Colors.Gray;
                canvas.DrawString(
                    emptyText,
                    leftPad,
                    topPad,
                    plotWidth,
                    plotHeight,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);
                return;
            }

            var path = new PathF();
            var coords = new List<PointF>(points.Count);

            for (int i = 0; i < points.Count; i++)
            {
                float x = points.Count == 1
                    ? leftPad + plotWidth / 2f
                    : leftPad + (plotWidth * i / (points.Count - 1));
                float ratio = (float)Math.Clamp(points[i].Value / maxVal, 0, 1);
                float y = topPad + plotHeight * (1f - ratio);
                coords.Add(new PointF(x, y));

                if (i == 0)
                    path.MoveTo(x, y);
                else
                    path.LineTo(x, y);
            }

            canvas.StrokeColor = Color.FromArgb("#6E6A7C");
            canvas.StrokeSize = 3f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.DrawPath(path);

            canvas.FillColor = Color.FromArgb("#6E6A7C");
            for (int i = 0; i < coords.Count; i++)
            {
                canvas.FillCircle(coords[i].X, coords[i].Y, 3.5f);

                if (points.Count <= 8 || i % 2 == 0 || i == points.Count - 1)
                {
                    canvas.FontSize = 10f;
                    canvas.FontColor = Colors.Gray;
                    canvas.DrawString(
                        points[i].Label,
                        coords[i].X - 18f,
                        topPad + plotHeight + 4f,
                        36f,
                        16f,
                        HorizontalAlignment.Center,
                        VerticalAlignment.Center);
                }
            }
        }
    }

    private sealed class SubjectsBarChartDrawable(StatisticsViewModel vm, Func<string> getLang) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var rows = vm.SubjectRows;
            if (rows.Count == 0)
            {
                string lang = getLang();
                string emptyText = lang == "en"
                    ? "Add subjects with grades"
                    : lang == "be"
                        ? "Дадайце прадметы з адзнакамі"
                        : "Добавьте предметы с оценками";

                canvas.FontSize = 13f;
                canvas.FontColor = Colors.Gray;
                canvas.DrawString(
                    emptyText,
                    0,
                    0,
                    dirtyRect.Width,
                    dirtyRect.Height,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);
                return;
            }

            float leftPad = 10f;
            float rightPad = 10f;
            float topPad = 20f;
            float bottomPad = 24f;

            float plotWidth = Math.Max(10f, dirtyRect.Width - leftPad - rightPad);
            float plotHeight = Math.Max(10f, dirtyRect.Height - topPad - bottomPad);
            double maxVal = Math.Max(1.0, vm.MaxScaleValue);

            canvas.StrokeColor = Color.FromArgb("#D0D3D9");
            canvas.StrokeSize = 1.5f;
            canvas.DrawLine(leftPad, topPad + plotHeight, leftPad + plotWidth, topPad + plotHeight);

            int count = rows.Count;
            float slotWidth = plotWidth / count;
            float barWidth = Math.Clamp(slotWidth * 0.42f, 12f, 36f);

            for (int i = 0; i < count; i++)
            {
                var row = rows[i];
                float ratio = (float)Math.Clamp(row.AverageValue / maxVal, 0, 1);
                float barHeight = Math.Max(4f, plotHeight * ratio);
                float centerX = leftPad + slotWidth * i + slotWidth / 2f;
                float barX = centerX - barWidth / 2f;
                float barY = topPad + plotHeight - barHeight;

                var paint = new LinearGradientPaint(
                    [
                        new PaintGradientStop(0f, Color.FromArgb("#7A7688")),
                        new PaintGradientStop(1f, Color.FromArgb("#C7C4D4"))
                    ],
                    new Point(0, 0),
                    new Point(0, 1));

                canvas.SetFillPaint(paint, new RectF(barX, barY, barWidth, barHeight));
                canvas.FillRoundedRectangle(barX, barY, barWidth, barHeight, 6f);

                canvas.FontSize = 11f;
                canvas.FontColor = Colors.DimGray;
                canvas.DrawString(
                    row.AverageText,
                    centerX - 24f,
                    barY - 16f,
                    48f,
                    14f,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);

                canvas.FontSize = 10f;
                canvas.FontColor = Colors.Gray;
                string shortName = row.Name.Length > 7 ? row.Name[..6] + "…" : row.Name;
                canvas.DrawString(
                    shortName,
                    centerX - slotWidth / 2f,
                    topPad + plotHeight + 4f,
                    slotWidth,
                    16f,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);
            }
        }
    }
}