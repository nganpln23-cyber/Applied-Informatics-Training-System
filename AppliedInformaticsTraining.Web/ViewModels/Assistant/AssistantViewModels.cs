using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.ViewModels.Assistant;

/// <summary>JSON returned to the learner's assistant panel.</summary>
public record AssistantReply(bool Ok, string Text, string Source, string? Message = null)
{
    public static AssistantReply Ai(string text) => new(true, text, "ai");
    public static AssistantReply Fallback(string text, string? message = null) => new(true, text, "fallback", message);
    public static AssistantReply Error(string message) => new(false, string.Empty, "none", message);
}

public class AssistantRequest
{
    [Range(1, int.MaxValue)]
    public int QuestionId { get; set; }

    public List<int> SelectedOptionIds { get; set; } = [];
}

public class DraftRequestViewModel
{
    [Required(ErrorMessage = "Please select a topic.")]
    [Display(Name = "Topic")]
    public int? TopicId { get; set; }

    public QuestionDifficulty Difficulty { get; set; } = QuestionDifficulty.Medium;

    [Display(Name = "Question type")]
    public QuestionType QuestionType { get; set; } = QuestionType.SingleChoice;

    [Range(1, 5, ErrorMessage = "Request between 1 and 5 drafts.")]
    [Display(Name = "Number of drafts")]
    public int Count { get; set; } = 3;

    [StringLength(500)]
    [Display(Name = "Extra instructions (optional)")]
    public string? Notes { get; set; }
}

public class DraftOptionViewModel
{
    [Required, StringLength(1000)]
    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}

public class DraftQuestionViewModel
{
    public bool Selected { get; set; } = true;

    [Required, StringLength(2000, MinimumLength = 5)]
    public string Content { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Explanation { get; set; }

    public List<DraftOptionViewModel> Options { get; set; } = [];

    /// <summary>Problems found when checking the draft (shown to the instructor, who must fix them in the editor).</summary>
    public List<string> Warnings { get; set; } = [];
}

public class DraftResult
{
    public bool Ok { get; set; }
    public string? Message { get; set; }
    public List<DraftQuestionViewModel> Drafts { get; set; } = [];
}

public class DraftPageViewModel
{
    public DraftRequestViewModel Request { get; set; } = new();
    public List<DraftQuestionViewModel> Drafts { get; set; } = [];
    public string? TopicName { get; set; }
    public bool AiConfigured { get; set; }
}

public class AIUsageFilter
{
    public string? Feature { get; set; }
    public AIRequestStatus? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public class AIUsageRowViewModel
{
    public DateTime CreatedAt { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Feature { get; set; } = string.Empty;
    public AIRequestStatus Status { get; set; }
    public string? Model { get; set; }
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int LatencyMs { get; set; }
    public int? QuestionId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class AIUsageSummary
{
    public int RequestsLast24h { get; set; }
    public int RequestsLast7d { get; set; }
    public int TokensLast7d { get; set; }
    public int FallbacksLast7d { get; set; }
    public int RateLimitedLast7d { get; set; }
    public int ErrorsLast7d { get; set; }
}

public class AIUsageIndexViewModel
{
    public AIUsageFilter Filter { get; set; } = new();
    public AIUsageSummary Summary { get; set; } = new();
    public Helpers.PaginatedList<AIUsageRowViewModel> Logs { get; set; } = null!;
    public bool AiConfigured { get; set; }
    public string Model { get; set; } = string.Empty;
    public int MaxRequestsPerHour { get; set; }
}
