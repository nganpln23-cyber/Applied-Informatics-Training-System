using System.Text.Json;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// One AI text provider (Anthropic Claude, Google Gemini, ...). The provider is picked by the "AI:Provider" setting,
/// so switching provider only needs a configuration change. Implementations never throw for API problems:
/// every failure comes back as an <see cref="AiCompletionStatus"/> that the caller turns into a friendly message.
/// </summary>
public interface IAiTextProvider
{
    /// <summary>Provider name shown to the Admin, e.g. "Anthropic".</summary>
    string Name { get; }

    /// <summary>Model id sent to the provider.</summary>
    string Model { get; }

    /// <summary>False when AI is disabled or no API key is configured.</summary>
    bool IsConfigured { get; }

    Task<AiCompletion> CompleteAsync(AiCompletionRequest request, CancellationToken ct = default);
}

public enum AiEffort
{
    Low = 1,
    Medium = 2
}

/// <param name="System">System instructions.</param>
/// <param name="Prompt">User message.</param>
/// <param name="MaxTokens">Upper bound for the answer (including thinking where the provider bills it as output).</param>
/// <param name="Effort">How much reasoning to spend. Providers without such a setting ignore it.</param>
/// <param name="JsonSchema">When set, the answer must be JSON matching this schema.</param>
public sealed record AiCompletionRequest(
    string System,
    string Prompt,
    int MaxTokens,
    AiEffort Effort = AiEffort.Low,
    IReadOnlyDictionary<string, JsonElement>? JsonSchema = null);

public enum AiCompletionStatus
{
    /// <summary>Answer received.</summary>
    Ok = 1,
    /// <summary>The provider is rate limiting us (HTTP 429). Try again in a few minutes.</summary>
    RateLimited = 2,
    /// <summary>The account ran out of credit or reached its spend limit / quota.</summary>
    QuotaExceeded = 3,
    /// <summary>No answer within AI:TimeoutSeconds.</summary>
    Timeout = 4,
    /// <summary>The model declined to answer (safety filter).</summary>
    Refused = 5,
    /// <summary>Provider overloaded, server error or network problem.</summary>
    Unavailable = 6,
    /// <summary>Not configured, bad key or an unexpected error.</summary>
    Error = 7
}

public sealed record AiCompletion(AiCompletionStatus Status, string Text, long InputTokens, long OutputTokens, string? Error)
{
    public bool IsOk => Status == AiCompletionStatus.Ok && !string.IsNullOrWhiteSpace(Text);

    public static AiCompletion Ok(string text, long input, long output) => new(AiCompletionStatus.Ok, text, input, output, null);

    public static AiCompletion Fail(AiCompletionStatus status, string error, long input = 0, long output = 0) =>
        new(status, string.Empty, input, output, error);
}
