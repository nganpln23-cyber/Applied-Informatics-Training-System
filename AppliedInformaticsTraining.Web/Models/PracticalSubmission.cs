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

    /// <summary>Uploaded file (Word / Excel / PowerPoint / PDF). Optional when the learner wrote the answer online.</summary>
    [StringLength(500)]
    public string? FilePath { get; set; }

    [StringLength(255)]
    public string? OriginalFileName { get; set; }

    /// <summary>
    /// Answer written in the online editor, stored as a Quill Delta (JSON). Images are embedded as resized JPEG
    /// data URLs. Rendered by Quill in read-only mode, so no HTML from the learner is ever output as markup.
    /// </summary>
    public string? OnlineContent { get; set; }

    /// <summary>Online spreadsheet of an Excel exercise, JSON {"cells":[[...]]}. Checked with ClosedXML like an uploaded .xlsx.</summary>
    public string? SheetContent { get; set; }

    /// <summary>Plain-text length of <see cref="OnlineContent"/>, for lists.</summary>
    public int OnlineTextLength { get; set; }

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