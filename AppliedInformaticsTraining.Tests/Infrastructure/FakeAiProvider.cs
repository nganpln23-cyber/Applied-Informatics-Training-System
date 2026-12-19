using AppliedInformaticsTraining.Web.Services.Interfaces;

namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>Mock AI provider: never calls the network. Tests set <see cref="Next"/> to choose the answer.</summary>
public class FakeAiProvider : IAiTextProvider
{
    public string Name => "Fake";
    public string Model => "fake-model";
    public bool IsConfigured => true;

    public int Calls;
    public string? LastPrompt;

    /// <summary>What the next calls return. Default: a short hint.</summary>
    public Func<AiCompletionRequest, AiCompletion> Next { get; set; } = Default;

    public static AiCompletion Default(AiCompletionRequest r) => AiCompletion.Ok("Gợi ý: hãy đọc kỹ lại yêu cầu của câu hỏi.", 120, 40);

    public void Reset() { Next = Default; Calls = 0; LastPrompt = null; }

    public Task<AiCompletion> CompleteAsync(AiCompletionRequest request, CancellationToken ct = default)
    {
        Interlocked.Increment(ref Calls);
        LastPrompt = request.Prompt;
        return Task.FromResult(Next(request));
    }
}
