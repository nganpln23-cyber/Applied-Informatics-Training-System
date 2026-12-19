using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.Assistant;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// Server-side AI assistant (Member 5). The API key never leaves the server. Every call is rate limited per user
/// and written to AIUsageLog. When the AI is not configured or fails, hints and explanations fall back to
/// rule-based text built from the question bank, so learners are never blocked.
/// </summary>
public interface IAssistantService
{
    /// <summary>True while the learner has an exam attempt in progress: no AI help at all then (exam integrity).</summary>
    Task<bool> IsInActiveExamAsync(string userId, CancellationToken ct = default);

    /// <summary>A hint for a question the learner is working on. Never reveals the correct option.</summary>
    Task<AssistantReply> GetHintAsync(string userId, int questionId, CancellationToken ct = default);

    /// <summary>Explains why the learner's answer was wrong. Only allowed after the learner has answered the question.</summary>
    Task<AssistantReply> ExplainAsync(string userId, int questionId, IReadOnlyCollection<int> selectedOptionIds,
        CancellationToken ct = default);

    /// <summary>Drafts questions for an instructor. Drafts are only returned; the instructor reviews and saves them unpublished.</summary>
    Task<DraftResult> DraftQuestionsAsync(string instructorId, DraftRequestViewModel request, CancellationToken ct = default);

    Task<PaginatedList<AIUsageRowViewModel>> GetUsageAsync(AIUsageFilter filter, int pageSize = 20,
        CancellationToken ct = default);

    Task<AIUsageSummary> GetUsageSummaryAsync(CancellationToken ct = default);

    bool IsConfigured { get; }
}
