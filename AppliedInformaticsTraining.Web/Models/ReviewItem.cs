using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// A question the learner got wrong, scheduled for review (simple spaced repetition). Owner: Member 5.
/// Wrong answer: due again tomorrow. Correct review: the interval grows 1 -> 3 -> 7 -> 14 days, then the item is mastered.
/// </summary>
public class ReviewItem
{
    public int ReviewItemId { get; set; }

    [Required]
    public string LearnerId { get; set; } = string.Empty;

    public ApplicationUser? Learner { get; set; }

    public int QuestionId { get; set; }

    public Question? Question { get; set; }

    public int IntervalDays { get; set; } = 1;

    public DateTime DueAt { get; set; }

    public int WrongCount { get; set; }

    public int CorrectStreak { get; set; }

    public bool IsMastered { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
