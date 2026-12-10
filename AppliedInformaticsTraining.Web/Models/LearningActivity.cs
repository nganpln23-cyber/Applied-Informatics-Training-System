using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// One graded learner result (a practice answer, an exam answer or a graded practical submission).
/// Owner: Member 5. Member 3 and Member 4 do not write this table directly: they call
/// <c>IProgressService.RecordQuestionResultsAsync</c> / <c>RecordPracticalResultAsync</c> after grading,
/// so progress, analytics and adaptive practice all read the same history.
/// </summary>
public class LearningActivity
{
    public long LearningActivityId { get; set; }

    [Required]
    public string LearnerId { get; set; } = string.Empty;

    public ApplicationUser? Learner { get; set; }

    public int TopicId { get; set; }

    public Topic? Topic { get; set; }

    /// <summary>Set for practice / exam answers; null for practical submissions.</summary>
    public int? QuestionId { get; set; }

    public Question? Question { get; set; }

    public LearningActivitySource Source { get; set; }

    /// <summary>For question answers: whether the answer was fully correct.</summary>
    public bool? IsCorrect { get; set; }

    /// <summary>For practical submissions: points awarded / maximum points.</summary>
    public decimal? Score { get; set; }

    public decimal? MaxScore { get; set; }

    /// <summary>Time spent on the question, when the caller knows it.</summary>
    public int? DurationSeconds { get; set; }

    /// <summary>Id of the exam attempt (Member 3) or practical submission (Member 4) this result belongs to.</summary>
    public int? SourceRefId { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
