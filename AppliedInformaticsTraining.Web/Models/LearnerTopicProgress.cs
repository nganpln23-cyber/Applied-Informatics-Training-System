using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// Cached progress of one learner in one topic. Owner: Member 5.
/// Always recalculated from <see cref="LearningActivity"/> rows, never edited by hand. Unique (LearnerId, TopicId).
/// </summary>
public class LearnerTopicProgress
{
    public int ProgressId { get; set; }

    [Required]
    public string LearnerId { get; set; } = string.Empty;

    public ApplicationUser? Learner { get; set; }

    public int TopicId { get; set; }

    public Topic? Topic { get; set; }

    public int AnsweredCount { get; set; }

    public int CorrectCount { get; set; }

    /// <summary>Accuracy over every answer in the topic, 0-100.</summary>
    public double Accuracy { get; set; }

    /// <summary>Accuracy over the most recent answers (window set in configuration), 0-100. Used to find weak topics.</summary>
    public double RecentAccuracy { get; set; }

    public int PracticalCount { get; set; }

    /// <summary>Average practical score as a percentage, when the learner has graded practical work in the topic.</summary>
    public double? PracticalAverage { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime? LastActivityAt { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
