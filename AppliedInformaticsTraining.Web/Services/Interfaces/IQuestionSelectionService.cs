using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

public record QuestionOptionDto(
    int OptionId,
    string Content,
    int DisplayOrder
);

public record QuestionForAttemptDto(
    int QuestionId,
    int TopicId,
    QuestionDifficulty Difficulty,
    QuestionType QuestionType,
    string Content,
    string? ImagePath,
    IReadOnlyList<QuestionOptionDto> Options
);

public interface IQuestionSelectionService
{
    /// <summary>
    /// Returns eligible published questions for learner practice or exam generation.
    /// Does not expose IsCorrect before grading.
    /// </summary>
    Task<IReadOnlyList<QuestionForAttemptDto>> GetQuestionsForSelectionAsync(
        int? topicId = null,
        QuestionDifficulty? difficulty = null,
        int? take = null,
        CancellationToken cancellationToken = default);
}