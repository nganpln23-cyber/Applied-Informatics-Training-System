using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AppliedInformaticsTraining.Web.Models;

public class PracticalExercise
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public int TopicId { get; set; }

    /// <summary>Word / Excel / PowerPoint (B3). Filled from the module for exercises created before this field existed.</summary>
    public OfficeApp OfficeApp { get; set; } = OfficeApp.Word;

    /// <summary>Reference solution as text (steps). Shown to learners only when the assignment opens the solution.</summary>
    [StringLength(4000)]
    public string? SolutionNote { get; set; }

    /// <summary>Starting data of the online spreadsheet (Excel exercises), JSON {"cells":[["A1","B1"],...]}. Formulas start with "=".</summary>
    public string? SheetTemplate { get; set; }

    public Topic? Topic { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal MaxScore { get; set; } = 10.0m;

    /// <summary>Minutes allowed from the moment the learner presses "Bắt đầu" (B04). Null = no limit, only the deadline of the class.</summary>
    public int? TimeLimitMinutes { get; set; }

    [StringLength(500)]
    public string? StarterFilePath { get; set; }

    [StringLength(255)]
    public string? StarterFileName { get; set; }

    [StringLength(500)]
    public string? SampleResultFilePath { get; set; }

    [StringLength(255)]
    public string? SampleResultFileName { get; set; }

    [StringLength(450)]
    public string CreatedById { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<GradingChecklist> Checklists { get; set; } = new List<GradingChecklist>();
    public ICollection<PracticalSubmission> Submissions { get; set; } = new List<PracticalSubmission>();
}