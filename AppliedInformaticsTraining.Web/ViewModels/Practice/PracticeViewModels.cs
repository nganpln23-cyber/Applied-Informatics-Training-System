using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.ViewModels.Practice;

public record PracticeTopicItem(int TopicId, string Name, int QuestionCount, double? Accuracy, int AnsweredCount);

public record PracticeModuleItem(int ModuleId, string Name, string? Description, IReadOnlyList<PracticeTopicItem> Topics)
{
    public int QuestionCount => Topics.Sum(t => t.QuestionCount);
}

public class PracticeCatalogViewModel
{
    public IReadOnlyList<PracticeModuleItem> Modules { get; init; } = [];
    public int DueReviews { get; init; }
    public int DefaultSetSize { get; init; } = 10;
}

/// <summary>An option shown before answering: no IsCorrect flag.</summary>
public record PracticeOptionItem(int OptionId, string Content);

public record PracticeQuestionItem(int QuestionId, string TopicName, QuestionDifficulty Difficulty, QuestionType QuestionType,
    string Content, string? ImagePath, IReadOnlyList<PracticeOptionItem> Options);

public class PracticeSessionViewModel
{
    public string Mode { get; init; } = "topic";
    public string Title { get; init; } = "Practice";
    public int? TopicId { get; init; }
    public int? ModuleId { get; init; }
    public int Count { get; init; }
    public IReadOnlyList<PracticeQuestionItem> Questions { get; init; } = [];
    public bool AiConfigured { get; set; }
}

public class PracticeAnswerRequest
{
    public int QuestionId { get; set; }
    public int[] SelectedOptionIds { get; set; } = [];
    /// <summary>Time on the question as measured by the browser; clamped on the server.</summary>
    public int? Seconds { get; set; }
}

public record PracticeAnswerResult(bool Ok, string? Message, bool IsCorrect, IReadOnlyList<int> CorrectOptionIds,
    IReadOnlyList<int> SelectedOptionIds, string? Explanation);
