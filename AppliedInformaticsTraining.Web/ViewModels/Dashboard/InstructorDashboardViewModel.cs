namespace AppliedInformaticsTraining.Web.ViewModels.Dashboard;

public record DashboardClassRow(int ClassId, string Code, string Name, int Learners, bool IsLocked, DateTime StartDate, DateTime EndDate);

public record DashboardSessionRow(int ClassId, string ClassCode, int SessionNumber, DateTime Date, TimeOnly Start, TimeOnly End,
    string? Room, string? Content);

public record DashboardSubmissionRow(int SubmissionId, string LearnerName, string ExerciseTitle, DateTime SubmittedAt);

public record DashboardAtRiskRow(string LearnerName, string UserName, string TopicName, double Accuracy, int Answered);

public record DashboardDueRow(int PracticeSetId, int AssignmentId, string SetTitle, string ClassCode, DateTime DueAt);

public class InstructorDashboardViewModel
{
    public string FullName { get; init; } = string.Empty;
    public int ClassCount { get; init; }
    public int OpenClassCount { get; init; }
    public int LearnerCount { get; init; }
    public int PendingGrading { get; init; }
    public int ReviewQueue { get; init; }
    public int DraftExams { get; init; }
    public int RejectedExams { get; init; }
    public int PendingRemovalRequests { get; init; }
    public int QuestionCount { get; init; }
    public int ExerciseCount { get; init; }
    public IReadOnlyList<DashboardClassRow> Classes { get; init; } = [];
    public IReadOnlyList<DashboardSessionRow> UpcomingSessions { get; init; } = [];
    public IReadOnlyList<DashboardSubmissionRow> WaitingSubmissions { get; init; } = [];
    public IReadOnlyList<DashboardAtRiskRow> AtRisk { get; init; } = [];
    public IReadOnlyList<DashboardDueRow> DueSoon { get; init; } = [];
    public double WeakAccuracy { get; init; }
}
