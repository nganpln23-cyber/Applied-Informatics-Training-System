using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

public class Question
{
    public int QuestionId { get; set; }

    [Display(Name = "Chủ đề")]
    public int TopicId { get; set; }

    public Topic? Topic { get; set; }

    [Required, StringLength(2000, MinimumLength = 5)]
    public string Content { get; set; } = string.Empty;

    public QuestionDifficulty Difficulty { get; set; } = QuestionDifficulty.Easy;

    public QuestionType QuestionType { get; set; } = QuestionType.SingleChoice;

    [StringLength(2000)]
    public string? Explanation { get; set; }

    /// <summary>Stores only a relative path under wwwroot (e.g. /uploads/questions/...).</summary>
    [StringLength(500)]
    public string? ImagePath { get; set; }

    public bool IsPublished { get; set; } = false;

    [Required]
    public string CreatedById { get; set; } = string.Empty;

    public ApplicationUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<AnswerOption> AnswerOptions { get; set; } = new List<AnswerOption>();
}