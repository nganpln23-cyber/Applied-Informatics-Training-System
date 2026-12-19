using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// An instructor cannot remove a learner from a class. They send this request with a reason; an Admin approves
/// (the enrollment is then soft deleted) or rejects it.
/// </summary>
public class EnrollmentRemovalRequest
{
    public int RequestId { get; set; }

    public int EnrollmentId { get; set; }
    public ClassEnrollment? Enrollment { get; set; }

    [Required]
    public string RequestedById { get; set; } = string.Empty;
    public ApplicationUser? RequestedBy { get; set; }

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    [Required, StringLength(500, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    public string? ReviewedById { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }

    public DateTime? ReviewedAt { get; set; }

    [StringLength(500)]
    public string? ReviewNote { get; set; }
}

public enum RequestStatus
{
    [Display(Name = "Chờ duyệt")] Pending = 1,
    [Display(Name = "Đã duyệt")] Approved = 2,
    [Display(Name = "Bị từ chối")] Rejected = 3
}
