namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Where a learning activity came from. Owner: Member 5.</summary>
public enum LearningActivitySource
{
    Practice = 1,
    Exam = 2,
    Practical = 3
}

/// <summary>Result of one AI assistant request (stored in <see cref="AIUsageLog"/>).</summary>
public enum AIRequestStatus
{
    Success = 1,
    /// <summary>The AI was unavailable or refused, so a rule-based answer was returned instead.</summary>
    Fallback = 2,
    RateLimited = 3,
    Rejected = 4,
    Error = 5
}

/// <summary>AI features that are logged and rate limited.</summary>
public static class AIFeatures
{
    public const string Hint = "Hint";
    public const string Explain = "Explain";
    public const string QuestionDraft = "QuestionDraft";

    public static readonly string[] All = [Hint, Explain, QuestionDraft];
}
