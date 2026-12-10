using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.ViewModels.Exams;

// ---------------- Instructor / Admin: exam configuration ----------------

public class ExamListFilter
{
    public string? Search { get; set; }
    public bool? Published { get; set; }
    public int Page { get; set; } = 1;
}

public record ExamListItemViewModel(int ExamId, string Title, int DurationMinutes, int QuestionCount, decimal PassScore,
    bool IsPublished, int RuleCount, int AttemptCount, string CreatedBy, DateTime CreatedAt);

public class ExamRuleInput
{
    [Display(Name = "Topic")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a topic.")]
    public int TopicId { get; set; }

    [Display(Name = "Difficulty")]
    public QuestionDifficulty? Difficulty { get; set; }

    [Display(Name = "Questions")]
    [Range(1, 200, ErrorMessage = "Each rule needs 1 to 200 questions.")]
    public int QuestionCount { get; set; } = 1;
}

public record TopicOption(int TopicId, string Name, TopicAvailabilityItem Available);

public record TopicAvailabilityItem(int Easy, int Medium, int Hard)
{
    public int Total => Easy + Medium + Hard;
}

public class ExamFormViewModel
{
    public int? ExamId { get; set; }

    [Required, StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "Duration (minutes)")]
    [Range(1, 240, ErrorMessage = "Duration must be between 1 and 240 minutes.")]
    public int DurationMinutes { get; set; } = 30;

    [Display(Name = "Pass score (%)")]
    [Range(0, 100, ErrorMessage = "Pass score must be between 0 and 100.")]
    public decimal PassScore { get; set; } = 50;

    [Display(Name = "Maximum attempts")]
    [Range(1, 50, ErrorMessage = "Maximum attempts must be between 1 and 50 (leave empty for unlimited).")]
    public int? MaxAttempts { get; set; }

    [Display(Name = "Shuffle questions")]
    public bool ShuffleQuestions { get; set; } = true;

    [Display(Name = "Shuffle answer options")]
    public bool ShuffleOptions { get; set; } = true;

    [Display(Name = "Show correct answers after submit")]
    public bool ShowAnswersAfterSubmit { get; set; } = true;

    [Display(Name = "Published")]
    public bool IsPublished { get; set; }

    public List<ExamRuleInput> Rules { get; set; } = [new()];

    // Lookups (not posted back)
    public IReadOnlyList<TopicOption> Topics { get; set; } = [];
    public int AttemptCount { get; set; }

    public int TotalQuestions => Rules.Sum(r => r.QuestionCount);
}

// ---------------- Learner: exams, taking, results ----------------

public class ExamCardViewModel
{
    public int ExamId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int DurationMinutes { get; init; }
    public int QuestionCount { get; init; }
    public decimal PassScore { get; init; }
    public int? MaxAttempts { get; init; }
    public int AttemptsUsed { get; init; }
    public decimal? BestScore { get; init; }
    public bool EverPassed { get; init; }
    public int? ActiveAttemptId { get; init; }
    public DateTime? ActiveExpiresAt { get; init; }
    public IReadOnlyList<string> Topics { get; init; } = [];

    public bool AttemptsLeft => MaxAttempts is null || AttemptsUsed < MaxAttempts;
}

public record TakeOptionViewModel(int OptionId, string Content);

public record TakeQuestionViewModel(int AttemptQuestionId, int Number, string Content, string? ImagePath,
    QuestionType QuestionType, IReadOnlyList<TakeOptionViewModel> Options, IReadOnlyList<int> SelectedOptionIds);

public class ExamTakeViewModel
{
    public int AttemptId { get; init; }
    public int ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public DateTime StartedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public int RemainingSeconds { get; init; }
    public int AutoSaveSeconds { get; init; }
    public decimal PassScore { get; init; }
    public bool IsFinished { get; init; }
    public IReadOnlyList<TakeQuestionViewModel> Questions { get; init; } = [];
}

public record ReviewOptionViewModel(int OptionId, string Content, bool IsCorrect, bool IsSelected);

public record ReviewQuestionViewModel(int Number, int QuestionId, string Content, string? ImagePath, QuestionType QuestionType,
    QuestionDifficulty Difficulty, string? Explanation, bool IsCorrect, bool Answered, IReadOnlyList<ReviewOptionViewModel> Options);

public class AttemptReviewViewModel
{
    public int AttemptId { get; init; }
    public int ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public string LearnerName { get; init; } = string.Empty;
    public string? LearnerEmail { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public ExamAttemptStatus Status { get; init; }
    public int DurationSeconds { get; init; }
    public int TotalQuestions { get; init; }
    public int CorrectCount { get; init; }
    public decimal Score { get; init; }
    public decimal PassScore { get; init; }
    public bool IsPassed { get; init; }
    public int TabSwitchCount { get; init; }
    /// <summary>False when the exam hides correct answers from learners after submission (staff always see them).</summary>
    public bool ShowAnswers { get; init; }
    public bool ForStaff { get; init; }
    public IReadOnlyList<ReviewQuestionViewModel> Questions { get; init; } = [];
}

public class AttemptListFilter
{
    public int? ExamId { get; set; }
    public ExamAttemptStatus? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public record AttemptRowViewModel(int AttemptId, int ExamId, string ExamTitle, string LearnerName, DateTime StartedAt,
    DateTime? SubmittedAt, ExamAttemptStatus Status, int DurationSeconds, int TotalQuestions, int? CorrectCount,
    decimal? Score, bool? IsPassed, int TabSwitchCount);

public class AttemptHistoryViewModel
{
    public AttemptListFilter Filter { get; init; } = new();
    public PaginatedList<AttemptRowViewModel> Items { get; init; } = new([], 0, 1, 15);
    public IReadOnlyList<(int ExamId, string Title)> Exams { get; init; } = [];
}

public class ExamAttemptsViewModel
{
    public int ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public decimal PassScore { get; init; }
    public AttemptListFilter Filter { get; init; } = new();
    public PaginatedList<AttemptRowViewModel> Items { get; init; } = new([], 0, 1, 15);
    public int Graded { get; init; }
    public decimal? AverageScore { get; init; }
    public double? PassRate { get; init; }
    public int InProgress { get; init; }
}

public static class ExamDisplay
{
    public static string Duration(int seconds) =>
        seconds >= 3600 ? $"{seconds / 3600}h {seconds % 3600 / 60:00}m" : $"{seconds / 60}m {seconds % 60:00}s";

    public static string StatusText(ExamAttemptStatus status) => status switch
    {
        ExamAttemptStatus.InProgress => "In progress",
        ExamAttemptStatus.Submitted => "Submitted",
        ExamAttemptStatus.AutoSubmitted => "Auto-submitted (time up)",
        _ => status.ToString()
    };

    public static string DifficultyText(QuestionDifficulty? d) => d?.ToString() ?? "Any";
}
