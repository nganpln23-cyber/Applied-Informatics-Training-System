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

    public bool IsPublished { get; set; }

    [Required]
    public string CreatedById { get; set; } = string.Empty;

    public ApplicationUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<ExamTopicRule> Rules { get; set; } = new List<ExamTopicRule>();

    public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
}
