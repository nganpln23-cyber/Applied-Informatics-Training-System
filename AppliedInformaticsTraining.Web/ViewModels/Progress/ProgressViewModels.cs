using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.ViewModels.Progress;

public enum TopicStatus
{
    NotStarted,
    InProgress,
    Weak,
    Completed
}

public class TopicProgressRow
{
    public int TopicId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public int ModuleId { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public int AnsweredCount { get; set; }
    public int CorrectCount { get; set; }
    public double Accuracy { get; set; }
    public double RecentAccuracy { get; set; }
    public int PracticalCount { get; set; }
    public double? PracticalAverage { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? LastActivityAt { get; set; }
    public TopicStatus Status { get; set; }

    /// <summary>Share of the completion requirement already reached, 0-100 (for the progress bar).</summary>
    public double CompletionPercent { get; set; }
}

public class ActivityRowViewModel
{
    public DateTime OccurredAt { get; set; }
    public LearningActivitySource Source { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public int? QuestionId { get; set; }
    public string? QuestionText { get; set; }
    public bool? IsCorrect { get; set; }
    public decimal? Score { get; set; }
    public decimal? MaxScore { get; set; }
    public int? DurationSeconds { get; set; }
}

public class DailyActivityPoint
{
    public DateOnly Day { get; set; }
    public int Answers { get; set; }
    public int Correct { get; set; }
}

public class LearnerDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int TotalTopics { get; set; }
    public int CompletedTopics { get; set; }
    public int StartedTopics { get; set; }
    public int QuestionsAnswered { get; set; }
    public double OverallAccuracy { get; set; }
    public int StudyStreakDays { get; set; }
    public int ActiveDaysLast30 { get; set; }
    public int DueReviews { get; set; }
    public int PracticalGraded { get; set; }
    public double? PracticalAverage { get; set; }
    public List<TopicProgressRow> Topics { get; set; } = [];
    public List<ActivityRowViewModel> RecentActivity { get; set; } = [];
    public List<ActivityRowViewModel> RecentPracticals { get; set; } = [];
    public List<DailyActivityPoint> Last14Days { get; set; } = [];
    public List<TopicRecommendation> WeakTopics { get; set; } = [];
}

public class ModuleMasteryGroup
{
    public string ModuleName { get; set; } = string.Empty;
    public List<TopicProgressRow> Topics { get; set; } = [];
    /// <summary>Counted over the whole module, not only the topics on this page.</summary>
    public int CompletedTopics { get; set; }
    public int TotalTopics { get; set; }
}

public class TopicFilter
{
    public string? Search { get; set; }
    public int? ModuleId { get; set; }
    public TopicStatus? Status { get; set; }
    public int Page { get; set; } = 1;
}

public class TopicMasteryViewModel
{
    public TopicFilter Filter { get; set; } = new();
    public PaginatedList<TopicProgressRow> Items { get; set; } = null!;
    public List<(int ModuleId, string Name)> ModuleOptions { get; set; } = [];

    public List<ModuleMasteryGroup> Modules { get; set; } = [];
    public double CompletionAccuracy { get; set; }
    public int MinAnswersForCompletion { get; set; }
    public double WeakAccuracy { get; set; }
}

public class ActivityFilter
{
    /// <summary>Keyword in the question, the topic or the module.</summary>
    public string? Search { get; set; }
    public LearningActivitySource? Source { get; set; }
    public int? TopicId { get; set; }
    public bool? Correct { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int Page { get; set; } = 1;
}

public class ActivityIndexViewModel
{
    public ActivityFilter Filter { get; set; } = new();
    public PaginatedList<ActivityRowViewModel> Items { get; set; } = null!;
    public List<(int TopicId, string Name)> Topics { get; set; } = [];
}

public class RecommendedQuestion
{
    public int QuestionId { get; set; }
    public string Content { get; set; } = string.Empty;
    public QuestionDifficulty Difficulty { get; set; }
    public bool PreviouslyWrong { get; set; }
}

public class TopicRecommendation
{
    public int TopicId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public TopicStatus Status { get; set; }
    public double? RecentAccuracy { get; set; }
    public int AnsweredCount { get; set; }
    public int PublishedQuestions { get; set; }
    public string Reason { get; set; } = string.Empty;
    /// <summary>Higher = more urgent.</summary>
    public double Priority { get; set; }
    public List<RecommendedQuestion> Questions { get; set; } = [];
}

public class ReviewQuestionRow
{
    public int ReviewItemId { get; set; }
    public int QuestionId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string TopicName { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
    public int WrongCount { get; set; }
    public int IntervalDays { get; set; }
}

public class RecommendationViewModel
{
    public List<TopicRecommendation> Topics { get; set; } = [];
    public List<ReviewQuestionRow> DueReviews { get; set; } = [];
    public int UpcomingReviews { get; set; }
    public double WeakAccuracy { get; set; }
    public int RecentWindow { get; set; }
}
