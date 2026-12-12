namespace StudyProgress.Core.Models;

public sealed class StudyWorkspaceData
{
    public List<SubjectItem> ActiveSubjects { get; set; } = [];
    public List<ArchivedSemester> ArchivedSemesters { get; set; } = [];
    public UserSettings Settings { get; set; } = new();
}