using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// One question of an attempt, stored as a snapshot (content, type, explanation, options and display order),
/// so editing or unpublishing the question later never changes historical results. Owner: Member 3.
/// </summary>
public class AttemptQuestion
{
    public int AttemptQuestionId { get; set; }

    public int AttemptId { get; set; }

    public ExamAttempt? Attempt { get; set; }

    /// <summary>The original question (kept for analytics and progress). Restrict: answered questions cannot be deleted.</summary>
    public int QuestionId { get; set; }

    public Question? Question { get; set; }

    public int TopicId { get; set; }

    public int DisplayOrder { get; set; }

    [Required, StringLength(2000)]
    public string Content { get; set; } = string.Empty;

    public QuestionType QuestionType { get; set; }

    public QuestionDifficulty Difficulty { get; set; }

    [StringLength(2000)]
    public string? Explanation { get; set; }

    [StringLength(500)]
    public string? ImagePath { get; set; }

    /// <summary>Null until graded.</summary>
    public bool? IsCorrect { get; set; }

    /// <summary>Seconds the question was open on the learner's screen (A05), reported by exam.js and capped by the server.</summary>
    public int TimeSpentSeconds { get; set; }

    public DateTime? AnsweredAt { get; set; }

    public ICollection<AttemptQuestionOption> Options { get; set; } = new List<AttemptQuestionOption>();

    public ICollection<AttemptAnswer> Answers { get; set; } = new List<AttemptAnswer>();
}

/// <summary>Snapshot of one answer option, in the shuffled order shown to the learner.</summary>
public class AttemptQuestionOption
{
    public int AttemptQuestionOptionId { get; set; }

    public int AttemptQuestionId { get; set; }

    public AttemptQuestion? AttemptQuestion { get; set; }

    /// <summary>Id of the original AnswerOption (no FK: the option may be edited or removed later).</summary>
    public int SourceOptionId { get; set; }

    [Required, StringLength(1000)]
    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public int DisplayOrder { get; set; }
}
