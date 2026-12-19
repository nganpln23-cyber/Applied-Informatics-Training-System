using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.StudyGames;

public record QuizOption(int OptionId, string Content);

public record QuizQuestion(int QuestionId, int Number, string Content, string? ImagePath, IReadOnlyList<QuizOption> Options);

/// <summary>A running quick quiz. Options come without IsCorrect; grading is done on the server.</summary>
public class QuickQuizPlayViewModel
{
    public int RunId { get; init; }
    public int TopicId { get; init; }
    public string TopicName { get; init; } = string.Empty;
    public string ModuleName { get; init; } = string.Empty;
    public int TimeLimitSeconds { get; init; }
    public int RemainingSeconds { get; init; }
    public IReadOnlyList<QuizQuestion> Questions { get; init; } = [];
}

public record QuizResultLine(int Number, string Content, string? Chosen, string CorrectAnswer, bool IsCorrect, string? Explanation);

public record LeaderboardRow(int Rank, string LearnerId, string Name, int Score, int Correct, int Total, int Seconds, DateTime At, bool IsMe);

public class LeaderboardViewModel
{
    public int TopicId { get; init; }
    public string TopicName { get; init; } = string.Empty;
    public string ModuleName { get; init; } = string.Empty;
    /// <summary>Who is ranked, e.g. "Lớp K02" or "các lớp của bạn".</summary>
    public string Scope { get; init; } = string.Empty;
    public IReadOnlyList<LeaderboardRow> Rows { get; init; } = [];
    /// <summary>The viewer's own row when it is below the top list.</summary>
    public LeaderboardRow? Me { get; init; }
    public int Participants { get; init; }
    public bool CanPlay { get; init; }
}

public class QuickQuizResultViewModel
{
    public int RunId { get; init; }
    public int TopicId { get; init; }
    public string TopicName { get; init; } = string.Empty;
    public int Correct { get; init; }
    public int Total { get; init; }
    public int Score { get; init; }
    public int TimeBonus { get; init; }
    public int DurationSeconds { get; init; }
    public int TimeLimitSeconds { get; init; }
    public bool Late { get; init; }
    public bool IsPersonalBest { get; init; }
    public IReadOnlyList<QuizResultLine> Lines { get; init; } = [];
    public LeaderboardViewModel Leaderboard { get; init; } = new();
}

/// <summary>Staff page: quick quiz ranking of one class in one topic.</summary>
public class StaffLeaderboardViewModel
{
    public int? ClassId { get; init; }
    public int? TopicId { get; init; }
    public SelectList Classes { get; init; } = null!;
    public SelectList Topics { get; init; } = null!;
    public LeaderboardViewModel? Board { get; init; }
}
