using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>One request to the AI assistant. Used for rate limiting and the admin usage report. Never stores API keys.</summary>
public class AIUsageLog
{
    public long LogId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    [Required, StringLength(40)]
    public string Feature { get; set; } = string.Empty;

    public AIRequestStatus Status { get; set; }

    [StringLength(80)]
    public string? Model { get; set; }

    public int? QuestionId { get; set; }

    public int? TopicId { get; set; }

    public int InputTokens { get; set; }

    public int OutputTokens { get; set; }

    public int LatencyMs { get; set; }

    [StringLength(500)]
    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
