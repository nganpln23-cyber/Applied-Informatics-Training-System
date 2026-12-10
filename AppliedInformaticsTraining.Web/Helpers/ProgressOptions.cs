namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Rules for topic completion and adaptive practice ("Progress" section of appsettings.json).</summary>
public class ProgressOptions
{
    public const string SectionName = "Progress";

    /// <summary>A topic is completed when accuracy reaches this percentage ...</summary>
    public double CompletionAccuracy { get; set; } = 80;

    /// <summary>... over at least this many answered questions.</summary>
    public int MinAnswersForCompletion { get; set; } = 10;

    /// <summary>A topic is weak when recent accuracy is below this percentage.</summary>
    public double WeakAccuracy { get; set; } = 60;

    /// <summary>Weakness is only judged after this many answers in the topic.</summary>
    public int MinAnswersForWeakness { get; set; } = 3;

    /// <summary>How many of the latest answers count towards "recent accuracy".</summary>
    public int RecentWindow { get; set; } = 10;

    /// <summary>Exam pass mark used by analytics, as a percentage of correct answers.</summary>
    public double ExamPassPercent { get; set; } = 50;
}

/// <summary>AI assistant settings ("AI" section). The API key comes from User Secrets or the ANTHROPIC_API_KEY environment variable.</summary>
public class AIOptions
{
    public const string SectionName = "AI";

    public bool Enabled { get; set; } = true;

    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>Leave empty in appsettings.json. Set with: dotnet user-secrets set "AI:ApiKey" "..."</summary>
    public string? ApiKey { get; set; }

    public int MaxRequestsPerHour { get; set; } = 20;

    public int MaxInputChars { get; set; } = 1000;

    public int MaxDraftsPerRequest { get; set; } = 5;

    public int TimeoutSeconds { get; set; } = 60;
}
