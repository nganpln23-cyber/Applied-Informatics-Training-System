using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>A question picked by hand for an exam in <see cref="ExamSelectionMode.Manual"/> mode.</summary>
public class ExamQuestion
{
    public int ExamId { get; set; }
    public Exam? Exam { get; set; }

    public int QuestionId { get; set; }
    public Question? Question { get; set; }

    public int DisplayOrder { get; set; }
}

/// <summary>A class an exam is published to. Learners only see published exams of their own classes.</summary>
public class ExamClass
{
    public int ExamId { get; set; }
    public Exam? Exam { get; set; }

    public int ClassId { get; set; }
    public CourseClass? Class { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public string AssignedById { get; set; } = string.Empty;
}

/// <summary>Full history of the approval workflow: who did what, when, and why.</summary>
public class ExamReviewHistory
{
    public int Id { get; set; }

    public int ExamId { get; set; }
    public Exam? Exam { get; set; }

    public ExamReviewAction Action { get; set; }

    public ExamStatus FromStatus { get; set; }

    public ExamStatus ToStatus { get; set; }

    [Required]
    public string ActorId { get; set; } = string.Empty;
    public ApplicationUser? Actor { get; set; }

    /// <summary>The other person involved, e.g. the assigned instructor or the delegated reviewer.</summary>
    public string? TargetUserId { get; set; }
    public ApplicationUser? TargetUser { get; set; }

    public DateTime At { get; set; } = DateTime.UtcNow;

    [StringLength(1000)]
    public string? Note { get; set; }
}
