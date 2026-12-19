using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models;
using Anthropic.Models.Beta.Messages;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations.AiProviders;

/// <summary>
/// Claude API provider (official Anthropic SDK). Registered as a singleton so the HTTP connections are reused.
/// Key: "AI:Anthropic:ApiKey", then the older "AI:ApiKey", then the ANTHROPIC_API_KEY environment variable.
/// </summary>
public sealed class AnthropicTextProvider : IAiTextProvider, IDisposable
{
    // Server-side fallback when a request is declined by a safety classifier (supported by Opus / Sonnet / Fable models).
    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    private readonly AnthropicClient? _client;
    private readonly AIOptions _opt;
    private readonly ILogger<AnthropicTextProvider> _logger;

    public AnthropicTextProvider(IOptions<AIOptions> options, IConfiguration config, ILogger<AnthropicTextProvider> logger)
    {
        _opt = options.Value;
        _logger = logger;
        Model = FirstNonEmpty(_opt.Anthropic.Model, _opt.Model) ?? "claude-opus-5-5";
        var apiKey = FirstNonEmpty(_opt.Anthropic.ApiKey, _opt.ApiKey, config["ANTHROPIC_API_KEY"]);
        if (_opt.Enabled && apiKey is not null)
        {
            _client = new AnthropicClient { ApiKey = apiKey, Timeout = TimeSpan.FromSeconds(Math.Max(10, _opt.TimeoutSeconds)) };
        }
    }

    public string Name => "Anthropic";

    public string Model { get; }

    public bool IsConfigured => _client is not null;

    public async Task<AiCompletion> CompleteAsync(AiCompletionRequest request, CancellationToken ct = default)
    {
        if (_client is null)
        {
            return AiCompletion.Fail(AiCompletionStatus.Error, "AI not configured");
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(10, _opt.TimeoutSeconds)));
        try
        {
            var outputConfig = new BetaOutputConfig { Effort = request.Effort == AiEffort.Medium ? Effort.Medium : Effort.Low };
            if (request.JsonSchema is not null)
            {
                outputConfig = outputConfig with { Format = new BetaJsonOutputFormat { Schema = request.JsonSchema } };
            }

            var parameters = new MessageCreateParams
            {
                Model = Model,
                MaxTokens = request.MaxTokens,
                System = request.System,
                OutputConfig = outputConfig,
                Messages = [new BetaUserMessageParam { Content = request.Prompt }],
            };
            if (SupportsServerFallback(Model))
            {
                parameters = parameters with { Betas = [FallbackBeta], Fallbacks = new Default() };
            }

            var response = await _client.Beta.Messages.Create(parameters, timeout.Token);
            var input = response.Usage.InputTokens;
            var output = response.Usage.OutputTokens;
            if (response.StopReason == "refusal")
            {
                return AiCompletion.Fail(AiCompletionStatus.Refused, "Refused", input, output);
            }

            var text = string.Concat(response.Content.Select(b => b.TryPickText(out var t) ? t.Text : string.Empty)).Trim();
            return text.Length == 0
                ? AiCompletion.Fail(AiCompletionStatus.Error, "Empty answer", input, output)
                : AiCompletion.Ok(text, input, output);
        }
        // Most specific first: a spend-limit 429 is not a temporary rate limit.
        catch (AnthropicEnforcedSpendLimitReachedException ex)
        {
            return Failed(AiCompletionStatus.QuotaExceeded, ex);
        }
        catch (AnthropicRateLimitException ex)
        {
            return Failed(AiCompletionStatus.RateLimited, ex);
        }
        catch (AnthropicOverloadedException ex)
        {
            return Failed(AiCompletionStatus.Unavailable, ex);
        }
        catch (Anthropic5xxException ex)
        {
            return Failed(AiCompletionStatus.Unavailable, ex);
        }
        catch (AnthropicApiException ex) when ((int)ex.StatusCode == 402)
        {
            return Failed(AiCompletionStatus.QuotaExceeded, ex);
        }
        catch (AnthropicIOException ex)
        {
            return Failed(AiCompletionStatus.Unavailable, ex);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            return Failed(AiCompletionStatus.Timeout, ex);
        }
        catch (Exception ex) when (ex is AnthropicServiceException or HttpRequestException or System.Text.Json.JsonException
                                       or InvalidOperationException)
        {
            return Failed(AiCompletionStatus.Error, ex);
        }
    }

    /// <summary>Haiku models have no server-side fallback; sending the beta to them would be rejected.</summary>
    private static bool SupportsServerFallback(string model) =>
        !model.Contains("haiku", StringComparison.OrdinalIgnoreCase);

    private AiCompletion Failed(AiCompletionStatus status, Exception ex)
    {
        _logger.LogWarning(ex, "Anthropic request failed with {Status}", status);
        return AiCompletion.Fail(status, ex.GetType().Name);
    }

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    public void Dispose() => (_client as IDisposable)?.Dispose();
}
