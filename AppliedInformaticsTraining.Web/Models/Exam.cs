using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// Exam configuration (Member 3). The question set is described by <see cref="ExamTopicRule"/> rows (the exam matrix);
/// every attempt gets its own generated, shuffled copy of the questions.
/// </summary>
public class Exam
{
    public int ExamId { get; set; }

    [Required, StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(1, 240)]
    public int DurationMinutes { get; set; } = 30;

    /// <summary>Total number of questions = sum of the rule counts (kept in sync by the service).</summary>
    [Range(1, 200)]
    public int QuestionCount { get; set; }

    /// <summary>Pass mark as a percentage of the maximum score.</summary>
    [Range(0, 100)]
    public decimal PassScore { get; set; } = 50;

    /// <summary>Null = unlimited attempts.</summary>
    [Range(1, 50)]
    public int? MaxAttempts { get; set; }

    public bool ShuffleQuestions { get; set; } = true;

    public bool ShuffleOptions { get; set; } = true;

    /// <summary>When false the learner only sees the score, not the correct answers, after submitting.</summary>
    public bool ShowAnswersAfterSubmit { get; set; } = true;

    /// <summary>True only while <see cref="Status"/> is Published (kept in sync by the service; learner queries use it).</summary>
    public bool IsPublished { get; set; }

    [Required]
    public string CreatedById { get; set; } = string.Empty;

    public ApplicationUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // ---------------- Approval workflow (B5) ----------------

    public ExamStatus Status { get; set; } = ExamStatus.Draft;

    public ExamSelectionMode SelectionMode { get; set; } = ExamSelectionMode.Random;

    /// <summary>Way 1: the instructor an Admin assigned to prepare this exam. They are its author.</summary>
    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }

    public string? AssignedById { get; set; }

    [StringLength(1000)]
    public string? AssignmentNote { get; set; }

    public DateTime? DueDate { get; set; }

    /// <summary>An instructor the Admin delegated to review this exam instead of an Admin.</summary>
    public string? ReviewerId { get; set; }
    public ApplicationUser? Reviewer { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public string? ReviewedById { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }

    public DateTime? ReviewedAt { get; set; }

    /// <summary>Reason of the last rejection (required when rejecting).</summary>
    [StringLength(1000)]
    public string? RejectReason { get; set; }

    public string? PublishedById { get; set; }

    public DateTime? PublishedAt { get; set; }

    /// <summary>"Upload đề": an optional PDF / DOCX attached to the exam, stored privately under App_Data.</summary>
    [StringLength(300)]
    public string? AttachmentPath { get; set; }

    [StringLength(255)]
    public string? AttachmentName { get; set; }

    public ICollection<ExamTopicRule> Rules { get; set; } = new List<ExamTopicRule>();

    public ICollection<ExamQuestion> Questions { get; set; } = new List<ExamQuestion>();

    public ICollection<ExamClass> Classes { get; set; } = new List<ExamClass>();

    public ICollection<ExamReviewHistory> History { get; set; } = new List<ExamReviewHistory>();

    public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
}
