using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations.AiProviders;

/// <summary>
/// Google Gemini provider through the REST endpoint "models/{model}:generateContent" with a plain HttpClient
/// (no extra package). Key: "AI:Gemini:ApiKey" or the GEMINI_API_KEY environment variable.
/// Note: on the Gemini free tier Google may use the content sent to improve its products (see docs/AI_API_REPORT.md).
/// </summary>
public sealed class GeminiTextProvider : IAiTextProvider
{
    public const string HttpClientName = "Gemini";

    private readonly IHttpClientFactory _httpFactory;
    private readonly AIOptions _opt;
    private readonly ILogger<GeminiTextProvider> _logger;
    private readonly string? _apiKey;

    public GeminiTextProvider(IHttpClientFactory httpFactory, IOptions<AIOptions> options, IConfiguration config,
        ILogger<GeminiTextProvider> logger)
    {
        _httpFactory = httpFactory;
        _opt = options.Value;
        _logger = logger;
        Model = string.IsNullOrWhiteSpace(_opt.Gemini.Model) ? "gemini-2.5-flash-lite" : _opt.Gemini.Model;
        var key = !string.IsNullOrWhiteSpace(_opt.Gemini.ApiKey) ? _opt.Gemini.ApiKey : config["GEMINI_API_KEY"];
        _apiKey = _opt.Enabled && !string.IsNullOrWhiteSpace(key) ? key : null;
    }

    public string Name => "Gemini";

    public string Model { get; }

    public bool IsConfigured => _apiKey is not null;

    public async Task<AiCompletion> CompleteAsync(AiCompletionRequest request, CancellationToken ct = default)
    {
        if (_apiKey is null)
        {
            return AiCompletion.Fail(AiCompletionStatus.Error, "AI not configured");
        }

        var generationConfig = new JsonObject { ["maxOutputTokens"] = request.MaxTokens };
        var prompt = request.Prompt;
        if (request.JsonSchema is not null)
        {
            // Ask for JSON; the schema goes into the prompt and the caller validates the result.
            generationConfig["responseMimeType"] = "application/json";
            prompt += "\n\nReturn only JSON that matches this JSON Schema:\n" + JsonSerializer.Serialize(request.JsonSchema);
        }

        var body = new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = request.System }) },
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = prompt })
            }),
            ["generationConfig"] = generationConfig
        };

        var baseUrl = string.IsNullOrWhiteSpace(_opt.Gemini.BaseUrl)
            ? "https://generativelanguage.googleapis.com/v1beta"
            : _opt.Gemini.BaseUrl.TrimEnd('/');
        using var message = new HttpRequestMessage(HttpMethod.Post,
            $"{baseUrl}/models/{Uri.EscapeDataString(Model)}:generateContent")
        {
            Content = JsonContent.Create(body)
        };
        message.Headers.Add("x-goog-api-key", _apiKey); // header, never in the URL, so it does not end up in logs

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(10, _opt.TimeoutSeconds)));
        try
        {
            var http = _httpFactory.CreateClient(HttpClientName);
            using var response = await http.SendAsync(message, timeout.Token);
            var json = await response.Content.ReadAsStringAsync(timeout.Token);

            if (!response.IsSuccessStatusCode)
            {
                var status = response.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests => json.Contains("quota", StringComparison.OrdinalIgnoreCase)
                        ? AiCompletionStatus.QuotaExceeded
                        : AiCompletionStatus.RateLimited,
                    HttpStatusCode.PaymentRequired => AiCompletionStatus.QuotaExceeded,
                    HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout => AiCompletionStatus.Timeout,
                    >= HttpStatusCode.InternalServerError => AiCompletionStatus.Unavailable,
                    _ => AiCompletionStatus.Error
                };
                _logger.LogWarning("Gemini request failed: HTTP {Status} ({Mapped})", (int)response.StatusCode, status);
                return AiCompletion.Fail(status, $"HTTP {(int)response.StatusCode}");
            }

            return Parse(json);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Gemini request timed out after {Seconds}s", _opt.TimeoutSeconds);
            return AiCompletion.Fail(AiCompletionStatus.Timeout, "Timeout");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Gemini request failed (network)");
            return AiCompletion.Fail(AiCompletionStatus.Unavailable, ex.GetType().Name);
        }
    }

    internal static AiCompletion Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            long input = 0, output = 0;
            if (root.TryGetProperty("usageMetadata", out var usage))
            {
                input = usage.TryGetProperty("promptTokenCount", out var p) ? p.GetInt64() : 0;
                output = (usage.TryGetProperty("candidatesTokenCount", out var c) ? c.GetInt64() : 0)
                         + (usage.TryGetProperty("thoughtsTokenCount", out var t) ? t.GetInt64() : 0);
            }

            if (root.TryGetProperty("promptFeedback", out var feedback) && feedback.TryGetProperty("blockReason", out _))
            {
                return AiCompletion.Fail(AiCompletionStatus.Refused, "Prompt blocked", input, output);
            }
            if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            {
                return AiCompletion.Fail(AiCompletionStatus.Error, "No candidates", input, output);
            }

            var first = candidates[0];
            var finish = first.TryGetProperty("finishReason", out var f) ? f.GetString() : null;
            if (finish is "SAFETY" or "PROHIBITED_CONTENT" or "BLOCKLIST" or "SPII" or "RECITATION")
            {
                return AiCompletion.Fail(AiCompletionStatus.Refused, finish, input, output);
            }

            var text = string.Empty;
            if (first.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts))
            {
                text = string.Concat(parts.EnumerateArray()
                    .Where(part => !(part.TryGetProperty("thought", out var th) && th.ValueKind == JsonValueKind.True))
                    .Select(part => part.TryGetProperty("text", out var tx) ? tx.GetString() : null)).Trim();
            }
            return text.Length == 0
                ? AiCompletion.Fail(AiCompletionStatus.Error, "Empty answer", input, output)
                : AiCompletion.Ok(text, input, output);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return AiCompletion.Fail(AiCompletionStatus.Error, "Malformed response");
        }
    }
}
