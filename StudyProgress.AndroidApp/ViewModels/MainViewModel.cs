using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;
using System.Collections.ObjectModel;
using System.Globalization;

namespace StudyProgress.AndroidApp.ViewModels;

public sealed partial class SubjectCardItem : ObservableObject
{
    public required SubjectItem Subject { get; init; }

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _averageText = "—";

    [ObservableProperty]
    private GradeColorTier _averageTier = GradeColorTier.None;

    [ObservableProperty]
    private string _targetText = "—";

    [ObservableProperty]
    private GradeColorTier _targetTier = GradeColorTier.None;

    [ObservableProperty]
    private bool _hasTarget;

    [ObservableProperty]
    private bool _isSelected;
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly AppStateService _state;
    private List<SubjectItem> _lastDeletedBackup = [];

    public MainViewModel(AppStateService state)
    {
        _state = state;
        _state.StateChanged += RefreshAll;
        _state.Localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Localization));
        RefreshAll();
    }

    public LocalizationService Localization => _state.Localization;

    public ObservableCollection<SubjectCardItem> Subjects { get; } = [];

    [ObservableProperty]
    private string _overallGoalText = "9";

    [ObservableProperty]
    private string _deltaText = "—";

    [ObservableProperty]
    private double? _deltaValue;

    [ObservableProperty]
    private GradeColorTier _summaryTier = GradeColorTier.None;

    [ObservableProperty]
    private string _overallAverageText = "—";

    [ObservableProperty]
    private GradeColorTier _overallAverageTier = GradeColorTier.None;

    [ObservableProperty]
    private string _daysText = "—";

    [ObservableProperty]
    private int _subjectsCount;

    [ObservableProperty]
    private bool _isSelectionMode;

    [ObservableProperty]
    private int _selectedCount;

    [ObservableProperty]
    private bool _canUndoDelete;

    // Модалка «Новый предмет»
    [ObservableProperty]
    private bool _isAddSubjectModalVisible;

    [ObservableProperty]
    private string _newSubjectName = string.Empty;

    [ObservableProperty]
    private string _newSubjectTeacher = string.Empty;

    [ObservableProperty]
    private double? _newSubjectTarget;

    // Модалка «Выберите свою цель»
    [ObservableProperty]
    private bool _isGoalPickerVisible;

    [ObservableProperty]
    private string _customGoalInput = string.Empty;

    public IReadOnlyList<int> ScaleButtons =>
        Enumerable.Range(1, (int)_state.Workspace.Settings.GradingScale).ToList();

    public void RefreshAll()
    {
        var settings = _state.Workspace.Settings;
        var active = _state.Workspace.ActiveSubjects;

        OnPropertyChanged(nameof(ScaleButtons));

        double? avg = _state.Calculator.CalculateOverallAverage(active, settings);
        OverallAverageText = _state.Calculator.FormatGrade(avg, settings.DecimalPlaces);
        OverallAverageTier = _state.Calculator.GetColorTier(avg, settings.GradingScale);

        OverallGoalText = _state.OverallGoal.HasValue
            ? _state.Calculator.FormatGrade(_state.OverallGoal, settings.DecimalPlaces)
            : "—";

        double? delta = _state.Calculator.CalculateDeltaFromTarget(avg, _state.OverallGoal, settings.DecimalPlaces);
        DeltaValue = delta;
        DeltaText = _state.Calculator.FormatDelta(delta, settings.DecimalPlaces);
        SummaryTier = delta.HasValue
            ? (delta.Value >= 0 ? GradeColorTier.High : GradeColorTier.VeryLow)
            : GradeColorTier.None;

        DaysText = _state.RemainingDays.HasValue
            ? Math.Max(0, _state.RemainingDays.Value).ToString(CultureInfo.CurrentCulture)
            : "—";

        SubjectsCount = active.Count;

        Subjects.Clear();
        foreach (var subj in active)
        {
            double? subjAvg = _state.Calculator.CalculateSubjectAverage(subj, settings);
            Subjects.Add(new SubjectCardItem
            {
                Subject = subj,
                Name = subj.Name,
                AverageText = _state.Calculator.FormatGrade(subjAvg, settings.DecimalPlaces),
                AverageTier = _state.Calculator.GetColorTier(subjAvg, settings.GradingScale),
                TargetText = subj.TargetGrade.HasValue
                    ? _state.Calculator.FormatGrade(subj.TargetGrade, settings.DecimalPlaces)
                    : "—",
                TargetTier = _state.Calculator.GetColorTier(subj.TargetGrade, settings.GradingScale),
                HasTarget = subj.TargetGrade.HasValue
            });
        }

        UpdateSelectionState();
    }

    [RelayCommand]
    private void ApplyDeadlineDate(DateTime? deadlineDate)
    {
        if (deadlineDate.HasValue)
        {
            int days = Math.Max(0, (deadlineDate.Value.Date - DateTime.Today).Days);
            DaysText = days.ToString(CultureInfo.CurrentCulture);
        }
        else
        {
            DaysText = "—";
        }
    }

    [RelayCommand]
    private void OpenAddSubjectModal()
    {
        NewSubjectName = string.Empty;
        NewSubjectTeacher = string.Empty;
        NewSubjectTarget = null;
        IsAddSubjectModalVisible = true;
    }

    [RelayCommand]
    private void CloseAddSubjectModal() => IsAddSubjectModalVisible = false;

    [RelayCommand]
    private void SelectNewSubjectTarget(object? goal) =>
        NewSubjectTarget = ParseNullableDouble(goal);

    [RelayCommand]
    private void SaveNewSubject()
    {
        if (!_state.Validator.IsValidSubjectName(NewSubjectName))
            return;

        var created = _state.Manager.CreateSubject(
            NewSubjectName,
            string.IsNullOrWhiteSpace(NewSubjectTeacher) ? null : NewSubjectTeacher,
            NewSubjectTarget);

        _state.Workspace.ActiveSubjects.Add(created);
        IsAddSubjectModalVisible = false;
        _state.Save();
    }

    [RelayCommand]
    private void OpenGoalPicker()
    {
        CustomGoalInput = _state.OverallGoal?.ToString() ?? string.Empty;
        IsGoalPickerVisible = true;
    }

    [RelayCommand]
    private void CloseGoalPicker() => IsGoalPickerVisible = false;

    [RelayCommand]
    private void SelectGoalValue(object? goal)
    {
        _state.OverallGoal = ParseNullableDouble(goal);
        IsGoalPickerVisible = false;
        _state.Save();
    }

    private static double? ParseNullableDouble(object? raw)
    {
        if (raw is null)
            return null;

        if (raw is double d)
            return d;

        if (raw is int i)
            return i;

        if (raw is float f)
            return f;

        if (raw is decimal dec)
            return (double)dec;

        if (double.TryParse(raw.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double inv))
            return inv;

        if (double.TryParse(raw.ToString(), NumberStyles.Any, CultureInfo.CurrentCulture, out double cur))
            return cur;

        return null;
    }

    [RelayCommand]
    private void ApplyCustomGoal()
    {
        if (string.IsNullOrWhiteSpace(CustomGoalInput))
        {
            SelectGoalValue(null);
            return;
        }

        if (_state.Validator.TryParseGrade(CustomGoalInput, _state.Workspace.Settings.GradingScale, out double parsed))
        {
            SelectGoalValue(parsed);
        }
    }

    [RelayCommand]
    private void DeleteSubject(SubjectCardItem? item)
    {
        if (item is null)
            return;

        DeleteSubjectsInternal([item.Subject]);
    }

    [RelayCommand]
    private void ArchiveSubject(SubjectCardItem? item)
    {
        if (item is null)
            return;

        var archived = _state.Manager.ArchiveCurrentSemester(
            item.Subject.Name,
            [item.Subject],
            _state.Workspace.Settings,
            item.Subject.TargetGrade);

        _state.Workspace.ArchivedSemesters.Insert(0, archived);
        _state.Workspace.ActiveSubjects.Remove(item.Subject);
        _state.Save();
    }

    [RelayCommand]
    private void ToggleSelectSubject(SubjectCardItem? item)
    {
        if (item is null)
            return;

        item.IsSelected = !item.IsSelected;
        IsSelectionMode = Subjects.Any(s => s.IsSelected);
        UpdateSelectionState();
    }

    [RelayCommand]
    private void ClearSelection()
    {
        foreach (var s in Subjects)
            s.IsSelected = false;

        IsSelectionMode = false;
        UpdateSelectionState();
    }

    [RelayCommand]
    private void DeleteSelectedSubjects()
    {
        var toDelete = Subjects.Where(s => s.IsSelected).Select(s => s.Subject).ToList();
        if (toDelete.Count == 0)
            return;

        IsSelectionMode = false;
        DeleteSubjectsInternal(toDelete);
    }

    [RelayCommand]
    private void UndoDelete()
    {
        if (_lastDeletedBackup.Count == 0)
            return;

        _state.Workspace.ActiveSubjects.AddRange(_lastDeletedBackup);
        _lastDeletedBackup.Clear();
        CanUndoDelete = false;
        _state.Save();
    }

    private void DeleteSubjectsInternal(List<SubjectItem> targets)
    {
        _lastDeletedBackup = targets;
        var ids = targets.Select(t => t.Id).ToHashSet();
        _state.Workspace.ActiveSubjects.RemoveAll(s => ids.Contains(s.Id));
        CanUndoDelete = true;
        _state.Save();
    }

    private void UpdateSelectionState() =>
        SelectedCount = Subjects.Count(s => s.IsSelected);
}