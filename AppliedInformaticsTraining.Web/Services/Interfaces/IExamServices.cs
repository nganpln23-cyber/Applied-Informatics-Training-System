using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.Exams;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Exam configuration for instructors (own exams) and administrators (all exams). Member 3.</summary>
public interface IExamManagementService
{
    Task<PaginatedList<ExamListItemViewModel>> GetExamsAsync(ExamListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default);

    Task<ExamFormViewModel> NewFormAsync(CancellationToken ct = default);

    Task<ExamFormViewModel?> GetFormAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>Re-fills the topic list and availability of a form that is shown again after a validation error.</summary>
    Task FillLookupsAsync(ExamFormViewModel form, CancellationToken ct = default);

    Task<(OperationResult Result, int ExamId)> CreateAsync(ExamFormViewModel form, string userId, CancellationToken ct = default);

    Task<OperationResult> UpdateAsync(int examId, ExamFormViewModel form, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> TogglePublishAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>Deletes an exam without attempts. An exam with attempts must be unpublished instead.</summary>
    Task<OperationResult> DeleteAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    Task<ExamAttemptsViewModel?> GetAttemptsAsync(int examId, AttemptListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default);

    /// <summary>Review of any attempt of an exam the user may manage; null when not permitted.</summary>
    Task<AttemptReviewViewModel?> GetAttemptReviewAsync(int attemptId, string userId, bool isAdmin, CancellationToken ct = default);
}

/// <summary>Result of saving answers during an exam.</summary>
public record SaveAnswerResult(bool Ok, bool Expired, int RemainingSeconds, string? Message = null);

/// <summary>The learner side of examinations: start, take, auto-save, submit, result and history. Member 3.</summary>
public interface IExaminationService
{
    Task<IReadOnlyList<ExamCardViewModel>> GetAvailableExamsAsync(string learnerId, CancellationToken ct = default);

    Task<ExamCardViewModel?> GetExamAsync(int examId, string learnerId, CancellationToken ct = default);

    /// <summary>Starts a new attempt, or returns the learner's active attempt. Safe against double clicks and parallel requests.</summary>
    Task<(OperationResult Result, int AttemptId)> StartAsync(int examId, string learnerId, CancellationToken ct = default);

    /// <summary>Null when the attempt does not belong to the learner. Expired attempts are graded first (Model.IsFinished = true).</summary>
    Task<ExamTakeViewModel?> GetTakeModelAsync(int attemptId, string learnerId, CancellationToken ct = default);

    Task<SaveAnswerResult> SaveAnswersAsync(int attemptId, string learnerId, IReadOnlyDictionary<int, int[]> answers,
        CancellationToken ct = default);

    /// <summary>Saves the last answers (if still within time) and grades the attempt. A second submit does nothing.</summary>
    Task<OperationResult> SubmitAsync(int attemptId, string learnerId, IReadOnlyDictionary<int, int[]>? answers,
        CancellationToken ct = default);

    /// <summary>Grades every in-progress attempt whose time (plus grace) is over. Returns how many were graded.</summary>
    Task<int> AutoSubmitExpiredAsync(CancellationToken ct = default);

    Task<AttemptReviewViewModel?> GetResultAsync(int attemptId, string learnerId, CancellationToken ct = default);

    Task<AttemptHistoryViewModel> GetHistoryAsync(string learnerId, AttemptListFilter filter, CancellationToken ct = default);

    Task LogTabHiddenAsync(int attemptId, string learnerId, CancellationToken ct = default);
}
