using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>One row of the exam matrix as entered on the form.</summary>
public record ExamRuleSpec(int TopicId, QuestionDifficulty? Difficulty, int QuestionCount);

/// <summary>Published, usable questions for one topic, by difficulty.</summary>
public record TopicAvailability(int TopicId, int Easy, int Medium, int Hard)
{
    public int Total => Easy + Medium + Hard;

    public int For(QuestionDifficulty? difficulty) => difficulty switch
    {
        QuestionDifficulty.Easy => Easy,
        QuestionDifficulty.Medium => Medium,
        QuestionDifficulty.Hard => Hard,
        _ => Total
    };
}

/// <summary>Builds the question set of an attempt from the exam matrix (Member 3).</summary>
public interface IExamGenerationService
{
    /// <summary>Counts published questions that have at least two options and one correct option.</summary>
    Task<IReadOnlyDictionary<int, TopicAvailability>> GetAvailabilityAsync(IEnumerable<int>? topicIds = null,
        CancellationToken ct = default);

    /// <summary>
    /// Checks the matrix (at least one rule, 1-200 questions, no duplicate topic+difficulty, active topics) and, when
    /// <paramref name="requireAvailability"/> is true, that it can be filled from the published question bank.
    /// Errors use the field "Rules".
    /// </summary>
    Task<OperationResult> ValidateMatrixAsync(IReadOnlyCollection<ExamRuleSpec> rules, bool requireAvailability = true,
        CancellationToken ct = default);

    /// <summary>
    /// Manual selection mode: 1-200 distinct questions; when <paramref name="requireEligible"/> is true every question
    /// must still be published, in an active topic, with at least two options and a correct one. Errors use "QuestionIds".
    /// </summary>
    Task<OperationResult> ValidateManualAsync(IReadOnlyCollection<int> questionIds, bool requireEligible = true,
        CancellationToken ct = default);

    /// <summary>Published, usable questions for the manual picker, grouped by module / topic.</summary>
    Task<IReadOnlyList<ViewModels.Exams.QuestionPickItem>> GetPickableQuestionsAsync(CancellationToken ct = default);

    /// <summary>
    /// Picks random questions for every rule (specific difficulty first, then "any"), never the same question twice,
    /// then shuffles questions/options when the exam asks for it. Returns snapshots ready to be added to an attempt.
    /// </summary>
    Task<(OperationResult Result, List<AttemptQuestion> Questions)> GenerateAsync(Exam exam, CancellationToken ct = default);
}
