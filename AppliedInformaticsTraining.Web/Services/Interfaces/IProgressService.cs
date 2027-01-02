using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.ViewModels.Progress;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>One graded answer, sent by Member 3 after grading a practice answer or an exam attempt.</summary>
public record QuestionResultInput(int QuestionId, bool IsCorrect, int? DurationSeconds = null);

/// <summary>
/// Learner progress (Member 5).
/// <para><b>Integration contract for Member 3 and Member 4</b> - call these after grading, inside the same request:</para>
/// <list type="bullet">
/// <item>Practice: <c>RecordQuestionResultsAsync(learnerId, LearningActivitySource.Practice, [new(questionId, isCorrect, seconds)])</c></item>
/// <item>Exam submit / auto-submit: <c>RecordQuestionResultsAsync(learnerId, LearningActivitySource.Exam, results, attemptId)</c></item>
/// <item>Practical graded: <c>RecordPracticalResultAsync(learnerId, topicId, score, maxScore, submissionId)</c></item>
/// </list>
/// </summary>
public interface IProgressService
{
    Task RecordQuestionResultsAsync(string learnerId, LearningActivitySource source,
        IReadOnlyCollection<QuestionResultInput> results, int? sourceRefId = null, CancellationToken ct = default);

    Task RecordPracticalResultAsync(string learnerId, int topicId, decimal score, decimal maxScore,
        int? submissionId = null, CancellationToken ct = default);

    /// <summary>Rebuilds the cached progress row of one learner in one topic from the activity history.</summary>
    Task<LearnerTopicProgress?> RecalculateTopicAsync(string learnerId, int topicId, CancellationToken ct = default);

    Task<LearnerDashboardViewModel> GetDashboardAsync(string learnerId, CancellationToken ct = default);

    Task<TopicMasteryViewModel> GetTopicMasteryAsync(string learnerId, TopicFilter? filter = null, CancellationToken ct = default);

    Task<PaginatedList<ActivityRowViewModel>> GetActivityAsync(string learnerId, ActivityFilter filter,
        int pageSize = 15, CancellationToken ct = default);

    /// <summary>True when the learner already has a graded answer for the question (used before showing explanations).</summary>
    Task<bool> HasAnsweredAsync(string learnerId, int questionId, CancellationToken ct = default);
}
