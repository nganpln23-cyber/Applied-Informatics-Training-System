using AppliedInformaticsTraining.Web.ViewModels.Practice;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Practice mode (Member 3): questions by topic, immediate grading and explanation.</summary>
public interface IPracticeService
{
    Task<PracticeCatalogViewModel> GetCatalogAsync(string learnerId, CancellationToken ct = default);

    /// <summary>
    /// Builds a practice set. <paramref name="mode"/> = "topic" (needs topicId), "module" (needs moduleId)
    /// or "review" (adaptive set from Member 5: due reviews, then weak topics). Questions never include IsCorrect.
    /// </summary>
    Task<PracticeSessionViewModel> BuildSessionAsync(string learnerId, string? mode, int? topicId, int? moduleId, int count,
        CancellationToken ct = default);

    /// <summary>Grades one answer on the server, records it in progress (Member 5) and returns the correct options.</summary>
    Task<PracticeAnswerResult> CheckAnswerAsync(string learnerId, PracticeAnswerRequest request, CancellationToken ct = default);
}
