using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;
using MauiColor = Microsoft.Maui.Graphics.Color;

namespace StudyProgress.AndroidApp.Views;

public partial class ArchivePage : ContentPage
{
    private readonly AppStateService _state;
    private readonly GradePaletteService _paletteService = new();
    private readonly MauiGradeColorProvider _gradeColorProvider;

    public ArchivePage(AppStateService state)
    {
        InitializeComponent();
        _state = state;
        _gradeColorProvider = new MauiGradeColorProvider(_paletteService);
        ApplyLocalization();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _state.StateChanged -= OnStateChanged;
        _state.StateChanged += OnStateChanged;
        _state.Localization.PropertyChanged -= OnLocalizationChanged;
        _state.Localization.PropertyChanged += OnLocalizationChanged;

        ApplyLocalization();
        RefreshArchivedList();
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
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ApplyLocalization();
            RefreshArchivedList();
        });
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

        PageTitleLabel.Text = isEn ? "Archive" : isBe ? "Архіў" : "Архив";
        EmptyArchiveLabel.Text = isEn
            ? "No archived subjects yet"
            : isBe
                ? "У архіве пакуль няма прадметаў"
                : "В архиве пока нет предметов";
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private void RefreshArchivedList()
    {
        ArchivedSubjectsContainer.Children.Clear();

        string code = GetCurrentLanguageCode();
        bool isEn = code == "en";
        bool isBe = code == "be";

        var archivedRecords = GetArchivedRecords();
        EmptyArchiveBox.IsVisible = archivedRecords.Count == 0;

        if (archivedRecords.Count == 0)
        {
            var ws = _state.Workspace;
            var props = ws?.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Select(p => p.Name)
                .Where(n => n.Contains("Arch", StringComparison.OrdinalIgnoreCase)
                         || n.Contains("Subj", StringComparison.OrdinalIgnoreCase)
                         || n.Contains("Sem", StringComparison.OrdinalIgnoreCase))
                .ToList() ?? [];

            
        }
       

        var scale = GetCurrentScale();
        var settings = _state.Workspace?.Settings;
        var decimals = settings?.DecimalPlaces ?? DecimalPlacesMode.One;

        foreach (var record in archivedRecords)
        {
            ArchivedSubjectsContainer.Children.Add(
                CreateArchivedSubjectCard(record, scale, decimals, settings, isEn, isBe));
        }
    }

    private Border CreateArchivedSubjectCard(
        ArchivedRecord record,
        GradingScaleType scale,
        DecimalPlacesMode decimals,
        object? settings,
        bool isEn,
        bool isBe)
    {
        var name = record.Title;
        var teacher = record.Subtitle;
        double? avg = record.Average ?? TryCalculateAverage(record.SubjectItem, settings);

        string avgText = "—";
        MauiColor badgeColor = MauiColor.FromArgb("#FFFFFF");

        if (avg.HasValue && !double.IsNaN(avg.Value) && !double.IsInfinity(avg.Value))
        {
            string fmt = decimals == DecimalPlacesMode.Two ? "0.00" : "0.0";
            avgText = avg.Value.ToString(fmt, CultureInfo.CurrentCulture);
            badgeColor = _gradeColorProvider.GetMauiColor(avg.Value, scale);
        }

        var badge = new Border
        {
            WidthRequest = 60,
            HeightRequest = 60,
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            BackgroundColor = badgeColor,
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = avgText,
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = MauiColor.FromArgb("#1C1B1F"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var infoStack = new VerticalStackLayout
        {
            Spacing = 4,
            VerticalOptions = LayoutOptions.Center
        };

        infoStack.Children.Add(new Label
        {
            Text = name,
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = MauiColor.FromArgb("#1C1B1F"),
            LineBreakMode = LineBreakMode.TailTruncation
        });

        if (!string.IsNullOrWhiteSpace(teacher))
        {
            infoStack.Children.Add(new Label
            {
                Text = teacher,
                FontSize = 13,
                TextColor = MauiColor.FromArgb("#79747E"),
                LineBreakMode = LineBreakMode.TailTruncation
            });
        }

        var restoreBtn = new Button
        {
            Text = isEn ? "Restore" : isBe ? "Вярнуць" : "Вернуть",
            FontSize = 13,
            HeightRequest = 38,
            Padding = new Thickness(12, 0),
            CornerRadius = 12,
            BackgroundColor = MauiColor.FromArgb("#C7B9FF"),
            TextColor = MauiColor.FromArgb("#1C1B1F"),
            VerticalOptions = LayoutOptions.Center
        };
        restoreBtn.Clicked += async (_, _) => await RestoreSubjectAsync(record);

        var deleteBtn = new Button
        {
            Text = "✕",
            FontSize = 15,
            WidthRequest = 38,
            HeightRequest = 38,
            Padding = 0,
            CornerRadius = 12,
            BackgroundColor = MauiColor.FromArgb("#FF9C9C"),
            TextColor = MauiColor.FromArgb("#1C1B1F"),
            VerticalOptions = LayoutOptions.Center
        };
        deleteBtn.Clicked += async (_, _) => await DeleteArchivedSubjectAsync(record);

        var actionsRow = new HorizontalStackLayout
        {
            Spacing = 6,
            VerticalOptions = LayoutOptions.Center
        };
        actionsRow.Children.Add(restoreBtn);
        actionsRow.Children.Add(deleteBtn);

        var grid = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(60)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            ],
            ColumnSpacing = 12,
            VerticalOptions = LayoutOptions.Center
        };

        Grid.SetColumn(badge, 0);
        Grid.SetColumn(infoStack, 1);
        Grid.SetColumn(actionsRow, 2);

        grid.Children.Add(badge);
        grid.Children.Add(infoStack);
        grid.Children.Add(actionsRow);

        return new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
            BackgroundColor = MauiColor.FromArgb("#F6F6F6"),
            Padding = new Thickness(12),
            Content = grid
        };
    }

    private async Task RestoreSubjectAsync(ArchivedRecord record)
    {
        if (_state.Workspace is not null)
        {
            if (record.SubjectItem is not null)
            {
                if (!_state.Workspace.ActiveSubjects.Any(s => s.Id == record.SubjectItem.Id))
                    _state.Workspace.ActiveSubjects.Add(record.SubjectItem);
            }
            else if (!string.IsNullOrWhiteSpace(record.Title))
            {
                var created = _state.Manager.CreateSubject(record.Title, null, null);
                _state.Workspace.ActiveSubjects.Add(created);
            }
        }

        RemoveRecordFromCollections(record);
        _state.Save();
        RefreshArchivedList();
        await Task.CompletedTask;
    }

    private async Task DeleteArchivedSubjectAsync(ArchivedRecord record)
    {
        string code = GetCurrentLanguageCode();
        bool isEn = code == "en";
        bool isBe = code == "be";

        bool confirmed = await DisplayAlertAsync(
            isEn ? "Delete subject?" : isBe ? "Выдаліць прадмет?" : "Удалить предмет?",
            record.Title,
            isEn ? "Delete" : isBe ? "Выдаліць" : "Удалить",
            isEn ? "Cancel" : isBe ? "Скасаваць" : "Отмена");

        if (!confirmed)
            return;

        RemoveRecordFromCollections(record);
        _state.Save();
        RefreshArchivedList();
    }

    private void RemoveRecordFromCollections(ArchivedRecord record)
    {
        if (record.OwnerCollection is IList ownerList && record.SubjectItem is not null && ownerList.Contains(record.SubjectItem))
        {
            ownerList.Remove(record.SubjectItem);
            if (ownerList.Count == 0 && record.ParentCollection is IList parentList && record.ParentEntry is not null)
            {
                parentList.Remove(record.ParentEntry);
            }
            return;
        }

        if (record.ParentCollection is IList parent && record.ParentEntry is not null && parent.Contains(record.ParentEntry))
        {
            parent.Remove(record.ParentEntry);
        }
    }

    private List<ArchivedRecord> GetArchivedRecords()
    {
        var result = new List<ArchivedRecord>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        string code = GetCurrentLanguageCode();
        string defaultArchiveTitle = code == "en" ? "Archive" : code == "be" ? "Архіў" : "Архив";

        object?[] containers = [_state, _state.Workspace];
        foreach (var container in containers)
        {
            if (container is null)
                continue;

            foreach (var prop in container.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (prop.Name.Equals("ActiveSubjects", StringComparison.OrdinalIgnoreCase)
                    || prop.Name.Equals("Subjects", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (prop.GetValue(container) is not IEnumerable enumerable || prop.GetValue(container) is string)
                    continue;

                bool isArchiveCollection = prop.Name.Contains("Arch", StringComparison.OrdinalIgnoreCase)
                                         || prop.Name.Contains("Sem", StringComparison.OrdinalIgnoreCase);

                IList? list = enumerable as IList;

                foreach (var item in enumerable)
                {
                    if (item is null)
                        continue;

                    if (item is SubjectItem subj && (isArchiveCollection || IsMarkedArchived(subj)))
                    {
                        if (!seen.Add(subj))
                            continue;

                        result.Add(new ArchivedRecord
                        {
                            Title = subj.Name,
                            Subtitle = subj.Teacher ?? string.Empty,
                            Average = TryCalculateAverage(subj, _state.Workspace?.Settings),
                            SubjectItem = subj,
                            ParentEntry = subj,
                            ParentCollection = list
                        });
                        continue;
                    }

                    if (isArchiveCollection)
                    {
                        var nestedList = FindNestedSubjectList(item);
                        string parentTitle = GetStringProp(item, "Title", "Name", "SubjectName", "SemesterName") ?? defaultArchiveTitle;
                        double? parentAvg = GetDoubleProp(item, "Average", "AverageScore", "Score", "Grade");

                        if (nestedList is not null && nestedList.Count > 0)
                        {
                            foreach (var nestedObj in nestedList)
                            {
                                if (nestedObj is null || !seen.Add(nestedObj))
                                    continue;

                                var nestedSubj = nestedObj as SubjectItem;
                                string title = nestedSubj?.Name
                                               ?? GetStringProp(nestedObj, "Name", "Title", "SubjectName")
                                               ?? parentTitle;
                                string subtitle = nestedSubj?.Teacher
                                                  ?? GetStringProp(nestedObj, "Teacher", "Subtitle")
                                                  ?? parentTitle;
                                double? avg = TryCalculateAverage(nestedObj, _state.Workspace?.Settings)
                                              ?? GetDoubleProp(nestedObj, "Average", "AverageScore", "Score", "Grade")
                                              ?? parentAvg;

                                result.Add(new ArchivedRecord
                                {
                                    Title = title,
                                    Subtitle = subtitle,
                                    Average = avg,
                                    SubjectItem = nestedSubj,
                                    ParentEntry = item,
                                    ParentCollection = list,
                                    OwnerCollection = nestedList
                                });
                            }
                        }
                        else if (seen.Add(item))
                        {
                            string subtitle = GetStringProp(item, "Teacher", "Subtitle", "SemesterName") ?? string.Empty;
                            result.Add(new ArchivedRecord
                            {
                                Title = parentTitle,
                                Subtitle = subtitle,
                                Average = parentAvg,
                                SubjectItem = null,
                                ParentEntry = item,
                                ParentCollection = list
                            });
                        }
                    }
                }
            }
        }

        return result;
    }

    private static IList? FindNestedSubjectList(object container)
    {
        foreach (var prop in container.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (prop.GetValue(container) is IList list && list.Count > 0)
            {
                return list;
            }
        }
        return null;
    }

    private static bool IsMarkedArchived(object item)
    {
        foreach (var prop in item.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (prop.Name.Contains("Arch", StringComparison.OrdinalIgnoreCase)
                && prop.GetValue(item) is bool b
                && b)
            {
                return true;
            }
        }
        return false;
    }

    private double? TryCalculateAverage(object? subject, object? settings)
    {
        if (subject is null)
            return null;

        if (subject is SubjectItem typedSubject && settings is not null)
        {
            try
            {
                var calcMethod = _state.Calculator.GetType().GetMethod("CalculateSubjectAverage");
                if (calcMethod is not null)
                {
                    var res = calcMethod.Invoke(_state.Calculator, [typedSubject, settings]);
                    if (res is double d)
                        return d;
                }
            }
            catch
            {
                // Игнорируем ошибку калькулятора и пробуем прочитать свойство
            }
        }

        return GetDoubleProp(subject, "Average", "AverageScore", "AverageValue", "Score", "Grade");
    }

    private static string? GetStringProp(object obj, params string[] names)
    {
        foreach (var name in names)
        {
            var val = obj.GetType().GetProperty(name)?.GetValue(obj)?.ToString();
            if (!string.IsNullOrWhiteSpace(val))
                return val;
        }
        return null;
    }

    private static double? GetDoubleProp(object obj, params string[] names)
    {
        foreach (var name in names)
        {
            var raw = obj.GetType().GetProperty(name)?.GetValue(obj);
            if (raw is null) continue;
            if (raw is double d && !double.IsNaN(d) && !double.IsInfinity(d)) return d;
            if (raw is float f && !float.IsNaN(f) && !float.IsInfinity(f)) return f;
            if (raw is decimal dec) return (double)dec;
            if (raw is int i) return i;
            if (double.TryParse(raw.ToString()?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
        }
        return null;
    }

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

    private sealed class ArchivedRecord
    {
        public string Title { get; init; } = string.Empty;
        public string Subtitle { get; init; } = string.Empty;
        public double? Average { get; init; }
        public SubjectItem? SubjectItem { get; init; }
        public object? ParentEntry { get; init; }
        public IList? ParentCollection { get; init; }
        public IList? OwnerCollection { get; init; }
    }
}