using AppliedInformaticsTraining.Web.ViewModels.Progress;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// Rule-based adaptive practice (Member 5). Weak topic = recent accuracy below the configured threshold;
/// missed questions are scheduled for review with growing intervals.
/// </summary>
public interface IAdaptivePracticeService
{
    Task<RecommendationViewModel> GetRecommendationsAsync(string learnerId, int questionsPerTopic = 5,
        CancellationToken ct = default);

    /// <summary>
    /// Question ids for an adaptive practice set: due reviews first, then questions from weak topics,
    /// then unseen questions. Member 3's practice page can load these through IQuestionSelectionService.
    /// </summary>
    Task<IReadOnlyList<int>> GetAdaptiveQuestionIdsAsync(string learnerId, int count = 10,
        CancellationToken ct = default);
}
