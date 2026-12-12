using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyProgress.AndroidApp.Services;
using StudyProgress.Core.Models;
using StudyProgress.Core.Services;

namespace StudyProgress.AndroidApp.ViewModels;

public enum DetailGradeSection
{
    Current,
    Works
}

public sealed partial class GradeRowItem : ObservableObject
{
    public required GradeEntry Entry { get; init; }

    [ObservableProperty]
    private string _valueText = string.Empty;

    [ObservableProperty]
    private GradeColorTier _tier = GradeColorTier.None;

    [ObservableProperty]
    private string _dateText = string.Empty;

    [ObservableProperty]
    private string _noteText = string.Empty;
}

public sealed partial class SubjectDetailViewModel : ObservableObject
{
    private readonly AppStateService _state;
    private readonly SubjectItem _subject;

    public SubjectDetailViewModel(AppStateService state, SubjectItem subject)
    {
        _state = state;
        _subject = subject;
        _state.StateChanged += Refresh;
        _state.Localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Localization));
        Refresh();
    }

    public LocalizationService Localization => _state.Localization;

    public ObservableCollection<GradeRowItem> CurrentGrades { get; } = [];
    public ObservableCollection<GradeRowItem> WorkGrades { get; } = [];

    [ObservableProperty]
    private string _subjectName = string.Empty;

    [ObservableProperty]
    private string _teacherText = string.Empty;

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
    private string _selectedCategoryTitle = string.Empty;

    [ObservableProperty]
    private DetailGradeSection _activeSection = DetailGradeSection.Current;

    [ObservableProperty]
    private double? _draftGrade;

    [ObservableProperty]
    private string _draftDateText = DateTime.Today.ToString("yyyy-MM-dd");

    [ObservableProperty]
    private string _draftNoteText = string.Empty;

    [ObservableProperty]
    private bool _isAddGradeModalVisible;

    [ObservableProperty]
    private bool _isEditSubjectModalVisible;

    [ObservableProperty]
    private string _editName = string.Empty;

    [ObservableProperty]
    private string _editTeacher = string.Empty;

    [ObservableProperty]
    private double? _editTarget;

    [ObservableProperty]
    private bool _isHowItWorksVisible;

    public IReadOnlyList<double> ScaleButtons =>
        Enumerable.Range(1, (int)_state.Workspace.Settings.GradingScale)
            .Select(x => (double)x)
            .ToList();

    public void Refresh()
    {
        var settings = _state.Workspace.Settings;

        SubjectName = _subject.Name;
        TeacherText = string.IsNullOrWhiteSpace(_subject.Teacher) ? "—" : _subject.Teacher!;

        double? avg = _state.Calculator.CalculateSubjectAverage(_subject, settings);
        AverageText = _state.Calculator.FormatGrade(avg, settings.DecimalPlaces);
        AverageTier = _state.Calculator.GetColorTier(avg, settings.GradingScale);

        HasTarget = _subject.TargetGrade.HasValue;
        TargetText = _subject.TargetGrade.HasValue
            ? _state.Calculator.FormatGrade(_subject.TargetGrade, settings.DecimalPlaces)
            : "—";
        TargetTier = _state.Calculator.GetColorTier(_subject.TargetGrade, settings.GradingScale);

        OnPropertyChanged(nameof(ScaleButtons));

        CurrentGrades.Clear();
        WorkGrades.Clear();

        foreach (var entry in _subject.Grades)
        {
            var row = CreateRow(entry, settings);
            if (entry.Label.StartsWith("[Work]", StringComparison.OrdinalIgnoreCase))
                WorkGrades.Add(row);
            else
                CurrentGrades.Add(row);
        }
    }

    private GradeRowItem CreateRow(GradeEntry entry, UserSettings settings)
    {
        double? val = entry.Value;
        string cleanLabel = entry.Label.StartsWith("[Work] ", StringComparison.OrdinalIgnoreCase)
            ? entry.Label[7..]
            : entry.Label;

        return new GradeRowItem
        {
            Entry = entry,
            ValueText = _state.Calculator.FormatGrade(val, settings.DecimalPlaces),
            Tier = _state.Calculator.GetColorTier(val, settings.GradingScale),
            DateText = entry.Date.ToString("dd.MM.yyyy"),
            NoteText = cleanLabel
        };
    }

    [RelayCommand]
    private void OpenAddCurrentGrade() => OpenAddGradeModal(DetailGradeSection.Current);

    [RelayCommand]
    private void OpenAddWorkGrade() => OpenAddGradeModal(DetailGradeSection.Works);

    private void OpenAddGradeModal(DetailGradeSection section)
    {
        ActiveSection = section;
        SelectedCategoryTitle = section == DetailGradeSection.Current
            ? Localization["CurrentGrades"]
            : Localization["Works"];
        DraftGrade = null;
        DraftDateText = DateTime.Today.ToString("yyyy-MM-dd");
        DraftNoteText = string.Empty;
        IsAddGradeModalVisible = true;
    }

    [RelayCommand]
    private void CloseAddGradeModal() => IsAddGradeModalVisible = false;

    [RelayCommand]
    private void PickDraftGrade(double value) => DraftGrade = value;

    [RelayCommand]
    private void SaveGrade()
    {
        if (!DraftGrade.HasValue)
            return;

        double maxScale = (double)_state.Workspace.Settings.GradingScale;
        if (DraftGrade.Value < 0 || DraftGrade.Value > maxScale)
            return;

        DateTime date = DateTime.TryParseExact(
            DraftDateText?.Trim(),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsedDate)
            ? parsedDate.Date
            : DateTime.Today;

        string note = DraftNoteText?.Trim() ?? string.Empty;
        string label = ActiveSection == DetailGradeSection.Works
            ? (string.IsNullOrEmpty(note) ? "[Work]" : $"[Work] {note}")
            : note;

        var entry = new GradeEntry
        {
            Value = DraftGrade.Value,
            Date = date,
            Label = label
        };

        _subject.Grades.Add(entry);
        IsAddGradeModalVisible = false;
        _state.Save();
    }

    [RelayCommand]
    private void DeleteGradeRow(GradeRowItem? row)
    {
        if (row is null)
            return;

        _subject.Grades.Remove(row.Entry);
        _state.Save();
    }

    [RelayCommand]
    private void OpenEditSubjectModal()
    {
        EditName = _subject.Name;
        EditTeacher = _subject.Teacher ?? string.Empty;
        EditTarget = _subject.TargetGrade;
        IsEditSubjectModalVisible = true;
    }

    [RelayCommand]
    private void CloseEditSubjectModal() => IsEditSubjectModalVisible = false;

    [RelayCommand]
    private void PickEditTarget(double value) => EditTarget = value;

    [RelayCommand]
    private void SaveSubjectEdits()
    {
        if (!_state.Validator.IsValidSubjectName(EditName))
            return;

        _subject.Name = EditName.Trim();
        _subject.Teacher = string.IsNullOrWhiteSpace(EditTeacher) ? null : EditTeacher.Trim();
        _subject.TargetGrade = EditTarget;

        IsEditSubjectModalVisible = false;
        _state.Save();
    }

    [RelayCommand]
    private void ToggleHowItWorks() => IsHowItWorksVisible = !IsHowItWorksVisible;
}