using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// Theory lesson of a topic ("slide lý thuyết"): an ordered list of slides written in the web editor by an instructor
/// or an admin. Learners of a class whose module contains the topic read it slide by slide.
/// </summary>
public class Lesson
{
    public int Id { get; set; }

    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Summary { get; set; }

    public int DisplayOrder { get; set; }

    /// <summary>Draft lessons are visible to their author and admins only.</summary>
    public bool IsPublished { get; set; }

    [Required, StringLength(450)]
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<LessonSlide> Slides { get; set; } = new List<LessonSlide>();
}

public class LessonSlide
{
    public int Id { get; set; }

    public int LessonId { get; set; }
    public Lesson? Lesson { get; set; }

    public int DisplayOrder { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Quill Delta JSON (text, formatting, images), checked by Helpers/OnlineAnswerHelper.cs.</summary>
    public string? Content { get; set; }
}

/// <summary>How far a learner got in a lesson.</summary>
public class LessonProgress
{
    public int LessonId { get; set; }
    public Lesson? Lesson { get; set; }

    [StringLength(450)]
    public string LearnerId { get; set; } = string.Empty;
    public ApplicationUser? Learner { get; set; }

    /// <summary>Highest slide number (1-based) the learner has opened.</summary>
    public int LastSlide { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
