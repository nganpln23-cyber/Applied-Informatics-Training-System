using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.OfficeExams;

namespace AppliedInformaticsTraining.Web.ViewModels.OfficeExams;

public record OfficeExamCard(OfficeExam Exam, bool CanStart, OfficeExamAttempt? Running, IReadOnlyList<OfficeExamAttempt> Finished)
{
    public int? BestScore => Finished.Count == 0 ? null : Finished.Max(a => a.Score);
}

public record OfficeExamTake(OfficeExam Exam, int AttemptId, int RemainingSeconds, IReadOnlyDictionary<int, OfficeExamFile> Files);

/// <summary>Marks saved with an attempt.</summary>
public record OfficeTaskMark(string Text, string HowTo, int Skill, bool Done);
public record OfficeProjectMark(string Title, bool Uploaded, List<OfficeTaskMark> Tasks);
public record OfficeExamMarks(List<string> Skills, List<OfficeProjectMark> Projects);

public record OfficeExamResult(OfficeExamAttempt Attempt, string Title, OfficeApp App, string LearnerName, OfficeExamMarks Marks, IReadOnlyDictionary<int, OfficeExamFile> Files)
{
    public bool Passed => Attempt.Score >= OfficeExam.PassScore;
}

public record OfficeExamRow(int Id, string ExamKey, string LearnerName, string UserName, DateTime StartedAt, DateTime? SubmittedAt, bool IsAutoSubmitted, int Score, int CorrectTasks, int TotalTasks);
public record OfficeExamResults(PaginatedList<OfficeExamRow> Items, string? Search, string? ExamKey);
