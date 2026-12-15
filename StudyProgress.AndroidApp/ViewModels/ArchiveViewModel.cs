using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;

namespace StudyProgress.AndroidApp.ViewModels;

public class ArchivedSubjectItem
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public string GradeText { get; init; } = "—";
    public SubjectItem? SourceSubject { get; init; }
    public object? RawArchiveEntry { get; init; }
    public IList? ParentCollection { get; init; }
}

public class ArchiveViewModel : INotifyPropertyChanged
{
    private readonly AppStateService? _appStateService;

    public ObservableCollection<ArchivedSubjectItem> ArchivedSubjects { get; } = [];

    public bool HasArchivedSubjects => ArchivedSubjects.Count > 0;
    public bool IsEmpty => ArchivedSubjects.Count == 0;

    public ICommand BackCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand RestoreSubjectCommand { get; }
    public ICommand DeleteSubjectCommand { get; }
    public ICommand RefreshCommand { get; }

    public ArchiveViewModel()
    {
        BackCommand = new Command(async () =>
        {
            if (Shell.Current is not null)
                await Shell.Current.GoToAsync("..");
        });

        AddCommand = new Command(() =>
        {
            LoadArchivedSubjects();
        });

        RestoreSubjectCommand = new Command<ArchivedSubjectItem>(RestoreSubject);
        DeleteSubjectCommand = new Command<ArchivedSubjectItem>(DeleteSubject);
        RefreshCommand = new Command(LoadArchivedSubjects);

        ArchivedSubjects.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasArchivedSubjects));
            OnPropertyChanged(nameof(IsEmpty));
        };
    }

    public ArchiveViewModel(AppStateService appStateService) : this()
    {
        _appStateService = appStateService;
        _appStateService.StateChanged += OnStateChanged;
        LoadArchivedSubjects();
    }

    private void OnStateChanged()
    {
        MainThread.BeginInvokeOnMainThread(LoadArchivedSubjects);
    }

    public void LoadArchivedSubjects()
    {
        ArchivedSubjects.Clear();

        if (_appStateService?.Workspace is null)
        {
            OnPropertyChanged(nameof(HasArchivedSubjects));
            OnPropertyChanged(nameof(IsEmpty));
            return;
        }

        var workspace = _appStateService.Workspace;
        var settings = workspace.Settings;

        if (workspace.ArchivedSemesters is IList archivedList)
        {
            for (int i = 0; i < archivedList.Count; i++)
            {
                var entry = archivedList[i];
                if (entry is null)
                    continue;

                if (entry is SubjectItem subj)
                {
                    ArchivedSubjects.Add(BuildFromSubject(subj, subj.Teacher ?? string.Empty, entry, archivedList));
                    continue;
                }

                var nestedSubjects = ExtractNestedSubjects(entry);
                string entryTitle = GetStringProp(entry, "Title", "Name", "SubjectName", "SemesterName") ?? "Архив";

                if (nestedSubjects.Count > 0)
                {
                    foreach (var nested in nestedSubjects)
                    {
                        string sub = string.IsNullOrWhiteSpace(nested.Teacher) ? entryTitle : nested.Teacher!;
                        ArchivedSubjects.Add(BuildFromSubject(nested, sub, entry, archivedList));
                    }
                }
                else
                {
                    double? score = GetDoubleProp(entry, "Average", "AverageScore", "Score", "Grade");
                    string gradeText = FormatScoreValue(score);
                    string subtitle = GetStringProp(entry, "Teacher", "Subtitle", "SemesterName") ?? string.Empty;
                    string id = GetStringProp(entry, "Id") ?? i.ToString(CultureInfo.InvariantCulture);

                    ArchivedSubjects.Add(new ArchivedSubjectItem
                    {
                        Id = id,
                        Title = entryTitle,
                        Subtitle = subtitle,
                        GradeText = gradeText,
                        SourceSubject = null,
                        RawArchiveEntry = entry,
                        ParentCollection = archivedList
                    });
                }
            }
        }

        OnPropertyChanged(nameof(HasArchivedSubjects));
        OnPropertyChanged(nameof(IsEmpty));
    }

    private ArchivedSubjectItem BuildFromSubject(
        SubjectItem subject,
        string subtitle,
        object rawEntry,
        IList parentList)
    {
        double? avg = _appStateService!.Calculator.CalculateSubjectAverage(subject, _appStateService.Workspace.Settings);
        return new ArchivedSubjectItem
        {
            Id = subject.Id.ToString(),
            Title = subject.Name,
            Subtitle = subtitle,
            GradeText = FormatScoreValue(avg),
            SourceSubject = subject,
            RawArchiveEntry = rawEntry,
            ParentCollection = parentList
        };
    }

    private string FormatScoreValue(double? value)
    {
        if (_appStateService is null || !value.HasValue || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            return "—";

        var formatMethod = _appStateService.GetType().GetMethod("FormatScore");
        if (formatMethod is not null && formatMethod.ReturnType == typeof(string))
        {
            var args = formatMethod.GetParameters().Length == 2
                ? new object?[] { value, null }
                : new object?[] { value };
            if (formatMethod.Invoke(_appStateService, args) is string formatted)
                return formatted;
        }

        return _appStateService.Calculator.FormatGrade(value, _appStateService.Workspace.Settings.DecimalPlaces);
    }

    private void RestoreSubject(ArchivedSubjectItem? item)
    {
        if (item is null || _appStateService?.Workspace is null)
            return;

        if (item.SourceSubject is not null)
        {
            if (!_appStateService.Workspace.ActiveSubjects.Any(s => s.Id == item.SourceSubject.Id))
                _appStateService.Workspace.ActiveSubjects.Add(item.SourceSubject);
        }
        else if (!string.IsNullOrWhiteSpace(item.Title))
        {
            var created = _appStateService.Manager.CreateSubject(item.Title, null, null);
            _appStateService.Workspace.ActiveSubjects.Add(created);
        }

        if (item.ParentCollection is not null && item.RawArchiveEntry is not null)
            item.ParentCollection.Remove(item.RawArchiveEntry);

        _appStateService.Save();
        LoadArchivedSubjects();
    }

    private void DeleteSubject(ArchivedSubjectItem? item)
    {
        if (item is null || _appStateService?.Workspace is null)
            return;

        if (item.ParentCollection is not null && item.RawArchiveEntry is not null)
            item.ParentCollection.Remove(item.RawArchiveEntry);

        _appStateService.Save();
        LoadArchivedSubjects();
    }

    private static List<SubjectItem> ExtractNestedSubjects(object container)
    {
        var list = new List<SubjectItem>();
        foreach (var prop in container.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.GetValue(container) is IEnumerable enumerable)
            {
                foreach (var obj in enumerable)
                {
                    if (obj is SubjectItem s)
                        list.Add(s);
                }
            }
        }
        return list;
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
            if (raw is double d && !double.IsNaN(d)) return d;
            if (raw is float f && !float.IsNaN(f)) return f;
            if (raw is decimal dec) return (double)dec;
            if (raw is int i) return i;
            if (double.TryParse(raw.ToString()?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
        }
        return null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}