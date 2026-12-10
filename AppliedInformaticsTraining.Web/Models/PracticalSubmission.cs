using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AppliedInformaticsTraining.Web.Models;

public enum SubmissionStatus
{
    [Display(Name = "Đã nộp")] Submitted = 0,
    [Display(Name = "Đã chấm")] Graded = 1
}

public class PracticalSubmission
{
    public int Id { get; set; }

    public int PracticalExerciseId { get; set; }
    public PracticalExercise PracticalExercise { get; set; } = null!;

    [Required, StringLength(450)]
    public string LearnerId { get; set; } = string.Empty;

    public ApplicationUser? Learner { get; set; }

    [Required, StringLength(500)]
    public string FilePath { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;

    [Column(TypeName = "decimal(5,2)")]
    public decimal? TotalScore { get; set; }

    public string? InstructorFeedback { get; set; }

    public DateTime? GradedAt { get; set; }

    [StringLength(450)]
    public string? GradedById { get; set; }

    public ICollection<SubmissionChecklistScore> ChecklistScores { get; set; } = new List<SubmissionChecklistScore>();
}

public class SubmissionChecklistScore
{
    public int Id { get; set; }

    public int PracticalSubmissionId { get; set; }
    public PracticalSubmission PracticalSubmission { get; set; } = null!;

    public int GradingChecklistId { get; set; }
    public GradingChecklist GradingChecklist { get; set; } = null!;

    [Column(TypeName = "decimal(5,2)")]
    public decimal EarnedPoints { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}