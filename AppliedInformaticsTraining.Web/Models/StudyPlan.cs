using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Study plan of a learner, generated from the date of the exam they aim for (A06). One plan per learner.</summary>
public class StudyPlan
{
    public int StudyPlanId { get; set; }

    [Required, StringLength(450)]
    public string LearnerId { get; set; } = string.Empty;

    public ApplicationUser? Learner { get; set; }

    [Required, StringLength(150)]
    public string Goal { get; set; } = string.Empty;

    public DateOnly TargetDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<StudyPlanItem> Items { get; set; } = new List<StudyPlanItem>();
}

public enum StudyPlanItemKind
{
    /// <summary>Lesson + practice questions of one topic.</summary>
    Topic = 1,

    /// <summary>Spaced-repetition review of wrong answers.</summary>
    Review = 2,

    MockExam = 3
}

public class StudyPlanItem
{
    public int StudyPlanItemId { get; set; }

    public int StudyPlanId { get; set; }

    public StudyPlan? StudyPlan { get; set; }

    public DateOnly Day { get; set; }

    public StudyPlanItemKind Kind { get; set; }

    /// <summary>Only for <see cref="StudyPlanItemKind.Topic"/>.</summary>
    public int? TopicId { get; set; }

    public Topic? Topic { get; set; }

    /// <summary>Questions to answer that day.</summary>
    public int QuestionTarget { get; set; }

    public DateTime? DoneAt { get; set; }
}
