using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// A learner in a class (ghi danh). Removing a learner added by mistake is a soft delete (IsDeleted + who / when / why);
/// locking a learner keeps all data but makes the class read-only for that learner.
/// </summary>
public class ClassEnrollment
{
    public int EnrollmentId { get; set; }

    public int ClassId { get; set; }
    public CourseClass? Class { get; set; }

    [Required]
    public string LearnerId { get; set; } = string.Empty;
    public ApplicationUser? Learner { get; set; }

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

    public string? EnrolledById { get; set; }

    // ---- lock of this one learner (the whole class can be locked on CourseClass) ----
    public bool IsLocked { get; set; }

    [StringLength(500)]
    public string? LockReason { get; set; }

    public DateTime? LockedAt { get; set; }

    // ---- soft delete (Admin only, for learners added by mistake) ----
    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletedById { get; set; }

    [StringLength(500)]
    public string? DeleteReason { get; set; }
}
