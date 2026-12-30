using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.OfficeExams;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// Exams done in the real Office application, like the MOS exam: download the file of each project, do the tasks,
/// upload it before the time is up. Files are marked on the server. Every learner method checks the owner.
/// </summary>
public interface IOfficeExamService
{
    /// <summary>Exams of the applications taught in the learner's classes.</summary>
    Task<IReadOnlyList<OfficeExamCard>> GetCardsAsync(string learnerId, CancellationToken ct = default);

    /// <summary>Starts an attempt, or returns the one that is still running.</summary>
    Task<(OperationResult Result, int AttemptId)> StartAsync(string examKey, string learnerId, CancellationToken ct = default);

    /// <summary>Null when the attempt is not the learner's. Marks the attempt first when its time is up.</summary>
    Task<(OfficeExamTake? Take, bool IsFinished)?> GetTakeAsync(int attemptId, string learnerId, CancellationToken ct = default);

    Task<OperationResult> UploadAsync(int attemptId, int projectNumber, IFormFile? file, string learnerId, CancellationToken ct = default);

    /// <summary>False when the attempt is not the learner's.</summary>
    Task<bool> SubmitAsync(int attemptId, string learnerId, CancellationToken ct = default);

    /// <summary>Marks attempts whose time ran out while the learner was away.</summary>
    Task<int> SubmitExpiredAsync(CancellationToken ct = default);

    /// <summary>Result for its owner, an instructor of the learner, or an admin; null otherwise or while it is running.</summary>
    Task<OfficeExamResult?> GetResultAsync(int attemptId, OfficeExamViewer viewer, CancellationToken ct = default);

    Task<OfficeExamResults> SearchAsync(OfficeExamViewer viewer, string? search, string? examKey, int page, CancellationToken ct = default);
}

public enum OfficeExamRole { Learner, Instructor, Admin }

public record OfficeExamViewer(string UserId, OfficeExamRole Role);
