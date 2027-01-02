using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.Exams;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// Exam configuration and the approval workflow (B5). Every method checks permissions itself, so a hidden button is
/// never the only protection:
/// - An instructor manages exams they created or were assigned to prepare; an Admin manages every exam.
/// - Content can change only in Nháp / Bị từ chối.
/// - Nobody approves an exam they created or prepared. An Admin, or the instructor delegated by an Admin, reviews it.
/// - Only an Admin publishes an approved exam, to one or more classes.
/// </summary>
public interface IExamManagementService
{
    Task<PaginatedList<ExamListItemViewModel>> GetExamsAsync(ExamListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default);

    /// <summary>Exams waiting for this user's review: every pending exam for an Admin (except their own), delegated ones for an instructor.</summary>
    Task<PaginatedList<ExamListItemViewModel>> GetReviewQueueAsync(string userId, bool isAdmin, int page, CancellationToken ct = default);

    Task<int> CountReviewQueueAsync(string userId, bool isAdmin, CancellationToken ct = default);

    Task<ExamFormViewModel> NewFormAsync(CancellationToken ct = default);

    Task<ExamFormViewModel?> GetFormAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>Re-fills the topic list, availability and question bank of a form shown again after a validation error.</summary>
    Task FillLookupsAsync(ExamFormViewModel form, CancellationToken ct = default);

    Task<(OperationResult Result, int ExamId)> CreateAsync(ExamFormViewModel form, string userId, CancellationToken ct = default);

    Task<OperationResult> UpdateAsync(int examId, ExamFormViewModel form, string userId, bool isAdmin, CancellationToken ct = default);

    Task<ExamAssignViewModel> NewAssignFormAsync(CancellationToken ct = default);

    Task FillAssignLookupsAsync(ExamAssignViewModel form, CancellationToken ct = default);

    /// <summary>Admin only: creates an empty draft and assigns an instructor to prepare it.</summary>
    Task<(OperationResult Result, int ExamId)> AssignAsync(ExamAssignViewModel form, string adminId, CancellationToken ct = default);

    Task<ExamDetailsViewModel?> GetDetailsAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> SubmitAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> WithdrawAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> AssignReviewerAsync(int examId, string? reviewerId, string adminId, CancellationToken ct = default);

    Task<OperationResult> ApproveAsync(int examId, string? note, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> RejectAsync(int examId, string? reason, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>Admin: any class. Instructor (isAdmin = false): only an approved exam they prepared, only to classes they teach;
    /// classes of other instructors already on the exam are kept.</summary>
    Task<OperationResult> PublishAsync(int examId, IReadOnlyCollection<int> classIds, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> UnpublishAsync(int examId, string adminId, CancellationToken ct = default);

    Task<OperationResult> ReopenAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>Deletes a draft / rejected exam without attempts.</summary>
    Task<OperationResult> DeleteAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>The private attachment of an exam the user may see (manager or reviewer); null when not permitted.</summary>
    Task<(string Path, string Name)?> GetAttachmentAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default);

    Task<ExamAttemptsViewModel?> GetAttemptsAsync(int examId, AttemptListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default);

    /// <summary>Excel file of the attempts matching the filter; null when the user may not manage the exam.</summary>
    Task<(string FileName, byte[] Content)?> ExportAttemptsAsync(int examId, AttemptListFilter filter, string userId, bool isAdmin,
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

    /// <summary>Saves how long each question was on screen (attemptQuestionId -> total seconds), for the average time per question.</summary>
    Task RecordTimesAsync(int attemptId, string learnerId, IReadOnlyDictionary<int, int>? times, CancellationToken ct = default);

    Task<AttemptHistoryViewModel> GetHistoryAsync(string learnerId, AttemptListFilter filter, CancellationToken ct = default);

    Task LogTabHiddenAsync(int attemptId, string learnerId, CancellationToken ct = default);

    /// <summary>Exam integrity log: the browser lost the connection during the attempt and is back (offline time in seconds, measured by the browser).</summary>
    Task LogReconnectedAsync(int attemptId, string learnerId, int offlineSeconds, CancellationToken ct = default);
}
