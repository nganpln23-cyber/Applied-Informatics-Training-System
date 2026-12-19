using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.ViewModels.Classes;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// Classes, enrollments, timetable, locking and removal of learners. Every method checks permissions itself
/// (Admin: all classes; Instructor: only classes they teach), so controllers cannot bypass the rules.
/// </summary>
public interface IClassService
{
    Task<PaginatedList<ClassListItemViewModel>> SearchAsync(ClassFilter filter, string userId, bool isAdmin, int pageSize = 15,
        CancellationToken ct = default);

    Task<ClassFormViewModel> NewFormAsync(CancellationToken ct = default);
    Task FillLookupsAsync(ClassFormViewModel form, CancellationToken ct = default);
    Task<ClassFormViewModel?> GetFormAsync(int classId, CancellationToken ct = default);

    /// <summary>Admin only. Creates the class and its timetable.</summary>
    Task<(OperationResult Result, int ClassId)> CreateAsync(ClassFormViewModel form, string adminId, CancellationToken ct = default);

    /// <summary>Admin only.</summary>
    Task<OperationResult> UpdateAsync(ClassFormViewModel form, string adminId, CancellationToken ct = default);

    Task<ClassDetailsViewModel?> GetDetailsAsync(int classId, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>Admin or the class instructor. <paramref name="userNames"/>: user names or e-mails, one per line or comma separated.</summary>
    Task<OperationResult> EnrollAsync(int classId, string userNames, string userId, bool isAdmin, CancellationToken ct = default);

    Task<SessionEditViewModel?> GetSessionAsync(int sessionId, CancellationToken ct = default);

    /// <summary>Admin only.</summary>
    Task<OperationResult> UpdateSessionAsync(SessionEditViewModel form, CancellationToken ct = default);

    /// <summary>Admin only: Auto (by end date), Locked or Unlocked.</summary>
    Task<OperationResult> SetClassLockAsync(int classId, ClassLockMode mode, string? reason, string adminId, CancellationToken ct = default);

    /// <summary>Admin only: lock / unlock one learner in a class (data is kept).</summary>
    Task<OperationResult> SetEnrollmentLockAsync(int enrollmentId, bool locked, string? reason, string adminId, CancellationToken ct = default);

    /// <summary>Admin only: soft delete of a learner added by mistake. A reason is required.</summary>
    Task<OperationResult> RemoveEnrollmentAsync(int enrollmentId, string reason, string adminId, CancellationToken ct = default);

    /// <summary>Instructor of the class: ask an Admin to remove a learner. A reason is required.</summary>
    Task<OperationResult> RequestRemovalAsync(int enrollmentId, string reason, string instructorId, CancellationToken ct = default);

    Task<PaginatedList<RemovalRequestRowViewModel>> GetRemovalRequestsAsync(RequestStatus? status, int page, int pageSize = 15,
        CancellationToken ct = default);

    Task<int> CountPendingRemovalRequestsAsync(CancellationToken ct = default);

    /// <summary>Admin only. Approving soft deletes the enrollment.</summary>
    Task<OperationResult> ReviewRemovalAsync(int requestId, bool approve, string? note, string adminId, CancellationToken ct = default);

    Task<List<LearnerClassViewModel>> GetLearnerClassesAsync(string learnerId, CancellationToken ct = default);
    Task<LearnerClassViewModel?> GetLearnerClassAsync(int classId, string learnerId, CancellationToken ct = default);
}

/// <summary>What a learner may do in one class.</summary>
public sealed record LearnerClassAccess(bool IsEnrolled, bool IsReadOnly, string? Reason)
{
    public static readonly LearnerClassAccess None = new(false, true, "Bạn không thuộc lớp học này.");
    public bool CanSubmit => IsEnrolled && !IsReadOnly;
}

/// <summary>Class-based access checks shared by exams, practical exercises and reference solutions.</summary>
public interface IClassAccessService
{
    Task<LearnerClassAccess> GetLearnerAccessAsync(string learnerId, int classId, CancellationToken ct = default);

    /// <summary>Classes the learner is enrolled in (not removed), locked or not.</summary>
    IQueryable<int> EnrolledClassIds(string learnerId);

    /// <summary>Classes where the learner may still submit work (enrolled, class and enrollment not locked).</summary>
    IQueryable<int> WritableClassIds(string learnerId);

    /// <summary>Classes taught by the instructor.</summary>
    IQueryable<int> InstructorClassIds(string instructorId);

    Task<bool> IsInstructorOfAsync(string instructorId, int classId, CancellationToken ct = default);
}

public static class ClassAuditActions
{
    public const string ClassCreated = "Class created";
    public const string ClassUpdated = "Class updated";
    public const string ClassLockChanged = "Class lock changed";
    public const string SessionUpdated = "Class session updated";
    public const string LearnerEnrolled = "Learner enrolled";
    public const string EnrollmentLockChanged = "Enrollment lock changed";
    public const string EnrollmentRemoved = "Enrollment removed";
    public const string RemovalRequested = "Enrollment removal requested";
    public const string RemovalApproved = "Enrollment removal approved";
    public const string RemovalRejected = "Enrollment removal rejected";
}
