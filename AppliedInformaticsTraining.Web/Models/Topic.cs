using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// A topic inside a module. Question (Member 2) and PracticalExercise (Member 4) reference <c>TopicId</c>.
/// Learner-facing queries should only show topics where <c>IsActive</c> and <c>Module.IsActive</c> are both true.
/// </summary>
public class Topic
{
    public int TopicId { get; set; }

    public int ModuleId { get; set; }

    public Module? Module { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}