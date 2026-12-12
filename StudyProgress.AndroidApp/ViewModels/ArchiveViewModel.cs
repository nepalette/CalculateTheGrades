using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.ViewModels;

public sealed partial class ArchivedSemesterCardItem : ObservableObject
{
    public required ArchivedSemester Semester { get; init; }

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _dateText = string.Empty;

    [ObservableProperty]
    private string _averageText = "—";

    [ObservableProperty]
    private GradeColorTier _tier = GradeColorTier.None;

    [ObservableProperty]
    private int _subjectsCount;
}

public sealed partial class ArchiveViewModel : ObservableObject
{
    private readonly AppStateService _state;

    public ArchiveViewModel(AppStateService state)
    {
        _state = state;
        _state.StateChanged += Refresh;
        _state.Localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Localization));
        Refresh();
    }

    public LocalizationService Localization => _state.Localization;

    public ObservableCollection<ArchivedSemesterCardItem> Semesters { get; } = [];

    [ObservableProperty]
    private bool _isCreateArchiveModalVisible;

    [ObservableProperty]
    private string _newSemesterTitle = string.Empty;

    public void Refresh()
    {
        var settings = _state.Workspace.Settings;

        Semesters.Clear();
        foreach (var sem in _state.Workspace.ArchivedSemesters)
        {
            double? avg = sem.AverageGrade ?? _state.Calculator.CalculateOverallAverage(sem.Subjects, settings);
            Semesters.Add(new ArchivedSemesterCardItem
            {
                Semester = sem,
                Title = string.IsNullOrWhiteSpace(sem.Title) ? "Semester" : sem.Title,
                DateText = sem.ArchivedDate.ToString("dd.MM.yyyy"),
                AverageText = _state.Calculator.FormatGrade(avg, settings.DecimalPlaces),
                Tier = _state.Calculator.GetColorTier(avg, settings.GradingScale),
                SubjectsCount = sem.SubjectsCount > 0 ? sem.SubjectsCount : sem.Subjects.Count
            });
        }
    }

    [RelayCommand]
    private void OpenCreateArchiveModal()
    {
        NewSemesterTitle = $"{DateTime.Today:yyyy} — Semester";
        IsCreateArchiveModalVisible = true;
    }

    [RelayCommand]
    private void CloseCreateArchiveModal() => IsCreateArchiveModalVisible = false;

    [RelayCommand]
    private void SaveCurrentSemesterToArchive()
    {
        if (_state.Workspace.ActiveSubjects.Count == 0)
            return;

        string title = string.IsNullOrWhiteSpace(NewSemesterTitle)
            ? $"{DateTime.Today:yyyy} — Semester"
            : NewSemesterTitle.Trim();

        var archived = _state.Manager.ArchiveCurrentSemester(
            title,
            _state.Workspace.ActiveSubjects,
            _state.Workspace.Settings,
            _state.OverallGoal);

        _state.Workspace.ArchivedSemesters.Insert(0, archived);
        _state.Workspace.ActiveSubjects.Clear();
        IsCreateArchiveModalVisible = false;
        _state.Save();
    }

    [RelayCommand]
    private void RestoreSemester(ArchivedSemesterCardItem? item)
    {
        if (item is null)
            return;

        foreach (var subj in item.Semester.Subjects)
            _state.Workspace.ActiveSubjects.Add(subj);

        _state.Workspace.ArchivedSemesters.Remove(item.Semester);
        _state.Save();
    }

    [RelayCommand]
    private void DeleteSemester(ArchivedSemesterCardItem? item)
    {
        if (item is null)
            return;

        _state.Workspace.ArchivedSemesters.Remove(item.Semester);
        _state.Save();
    }
}