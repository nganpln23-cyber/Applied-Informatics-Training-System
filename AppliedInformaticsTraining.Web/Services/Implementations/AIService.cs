using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Assistant;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>
/// AI assistant (Member 5). Runs only on the server and talks to the configured <see cref="IAiTextProvider"/>
/// (Anthropic or Gemini, chosen by "AI:Provider"). Keys come from User Secrets / environment variables and are never
/// sent to the browser. Provider failures (rate limit, quota, timeout, outage) become friendly messages plus a
/// rule-based fallback, so a page never breaks because of the AI.
/// </summary>
public class AIService : IAssistantService
{
    private const string TutorSystemPrompt =
        "You are a patient tutor in an applied informatics course for university students " +
        "(computer basics, Word processing, spreadsheets, presentations, internet and security). " +
        "Always answer in Vietnamese. " +
        "Write plain text in at most 120 words, no headings, no markdown tables. " +
        "Base the answer only on the question and options you are given; if they look wrong or ambiguous, say so briefly.";

    private readonly ApplicationDbContext _db;
    private readonly IProgressService _progress;
    private readonly IAuditService _audit;
    private readonly ILogger<AIService> _logger;
    private readonly AIOptions _opt;
    private readonly IAiTextProvider _ai;

    public AIService(ApplicationDbContext db, IProgressService progress, IAuditService audit,
        IOptions<AIOptions> options, IAiTextProvider ai, ILogger<AIService> logger)
    {
        _db = db;
        _progress = progress;
        _audit = audit;
        _logger = logger;
        _opt = options.Value;
        _ai = ai;
    }

    public bool IsConfigured => _ai.IsConfigured;

    /// <summary>Friendly Vietnamese text for a provider failure (no technical details for the user).</summary>
    internal static string FailureMessage(AiCompletionStatus status) => status switch
    {
        AiCompletionStatus.RateLimited => "Trợ lý AI đang quá tải, vui lòng thử lại sau ít phút.",
        AiCompletionStatus.QuotaExceeded => "Trợ lý AI đã hết hạn mức sử dụng. Vui lòng báo quản trị viên.",
        AiCompletionStatus.Timeout => "Trợ lý AI phản hồi quá lâu, vui lòng thử lại.",
        AiCompletionStatus.Refused => "AI không trả lời được câu này.",
        AiCompletionStatus.Unavailable => "Dịch vụ AI tạm thời không khả dụng, vui lòng thử lại sau.",
        _ => "Trợ lý AI gặp lỗi, vui lòng thử lại sau."
    };

    internal const string ExamLockedMessage = "Trợ lý AI tạm khóa trong lúc bạn đang làm bài thi.";

    /// <summary>Exam integrity: no AI help at all while the learner has an exam attempt in progress.</summary>
    public Task<bool> IsInActiveExamAsync(string userId, CancellationToken ct = default) => InActiveExamAsync(userId, ct);

    private Task<bool> InActiveExamAsync(string userId, CancellationToken ct) =>
        _db.ExamAttempts.AnyAsync(a => a.LearnerId == userId && a.Status == ExamAttemptStatus.InProgress, ct);

    // ------------------------------------------------------------------ learner: hint

    public async Task<AssistantReply> GetHintAsync(string userId, int questionId, CancellationToken ct = default)
    {
        var question = await LoadQuestionAsync(questionId, ct);
        if (question is null)
        {
            return AssistantReply.Error("Không tìm thấy câu hỏi.");
        }

        if (await InActiveExamAsync(userId, ct))
        {
            await LogAsync(userId, AIFeatures.Hint, AIRequestStatus.Rejected, question, error: "Active exam attempt");
            return AssistantReply.Error(ExamLockedMessage);
        }

        var limit = await CheckRateLimitAsync(userId, AIFeatures.Hint, questionId, question.TopicId, ct);
        if (limit is not null) return limit;

        var fallback = RuleBasedHint(question);
        var prompt = new StringBuilder()
            .AppendLine("A learner is answering this question and asked for a hint.")
            .AppendLine("Give ONE short hint that points to the concept or the feature to think about.")
            .AppendLine("Do NOT say which option is correct, do NOT quote the correct option, and do NOT rule options out until only one remains.")
            .AppendLine()
            .Append(FormatQuestion(question, includeAnswers: false))
            .ToString();

        return await AskAsync(userId, AIFeatures.Hint, prompt, fallback, question, ct);
    }

    // ------------------------------------------------------------------ learner: explanation

    public async Task<AssistantReply> ExplainAsync(string userId, int questionId, IReadOnlyCollection<int> selectedOptionIds,
        CancellationToken ct = default)
    {
        var question = await LoadQuestionAsync(questionId, ct);
        if (question is null)
        {
            return AssistantReply.Error("Không tìm thấy câu hỏi.");
        }

        if (await InActiveExamAsync(userId, ct))
        {
            await LogAsync(userId, AIFeatures.Explain, AIRequestStatus.Rejected, question, error: "Active exam attempt");
            return AssistantReply.Error(ExamLockedMessage);
        }

        // Integrity rule: the correct answer is only explained after the learner has submitted an answer.
        if (!await _progress.HasAnsweredAsync(userId, questionId, ct))
        {
            await LogAsync(userId, AIFeatures.Explain, AIRequestStatus.Rejected, question, error: "Question not answered yet");
            return AssistantReply.Error("Hãy nộp câu trả lời trước rồi mới hỏi giải thích.");
        }

        var limit = await CheckRateLimitAsync(userId, AIFeatures.Explain, questionId, question.TopicId, ct);
        if (limit is not null) return limit;

        var selected = question.AnswerOptions.Where(o => selectedOptionIds.Contains(o.OptionId)).ToList();
        var fallback = RuleBasedExplanation(question, selected);

        var prompt = new StringBuilder()
            .AppendLine("The learner answered this question. Explain briefly why the correct option(s) are right" +
                        (selected.Count > 0 ? " and why the learner's choice is not." : "."))
            .AppendLine("Finish with one sentence the learner can remember next time.")
            .AppendLine()
            .Append(FormatQuestion(question, includeAnswers: true))
            .AppendLine()
            .AppendLine("Learner's choice: " + (selected.Count == 0
                ? "(not provided)"
                : string.Join("; ", selected.Select(o => $"{Letter(question, o)}. {o.Content}"))))
            .AppendLine(string.IsNullOrWhiteSpace(question.Explanation) ? "" : "Instructor's explanation: " + question.Explanation)
            .ToString();

        return await AskAsync(userId, AIFeatures.Explain, prompt, fallback, question, ct);
    }

    // ------------------------------------------------------------------ instructor: drafts

    public async Task<DraftResult> DraftQuestionsAsync(string instructorId, DraftRequestViewModel request, CancellationToken ct = default)
    {
        var topic = await _db.Topics.AsNoTracking()
            .Where(t => t.TopicId == request.TopicId)
            .Select(t => new { t.TopicId, t.Name, t.Description, ModuleName = t.Module!.Name })
            .FirstOrDefaultAsync(ct);
        if (topic is null)
        {
            return new DraftResult { Message = "Chủ đề đã chọn không tồn tại." };
        }
        if (!_ai.IsConfigured)
        {
            return new DraftResult { Message = "Trợ lý AI chưa được cấu hình (thiếu API key) nên không thể tạo câu nháp." };
        }

        var limit = await CheckRateLimitAsync(instructorId, AIFeatures.QuestionDraft, null, topic.TopicId, ct);
        if (limit is not null)
        {
            return new DraftResult { Message = limit.Message };
        }

        var count = Math.Clamp(request.Count, 1, _opt.MaxDraftsPerRequest);
        var notes = Truncate(request.Notes, 500);
        var existing = await _db.Questions.AsNoTracking()
            .Where(q => q.TopicId == topic.TopicId)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => q.Content)
            .Take(15)
            .ToListAsync(ct);

        var typeRule = request.QuestionType == QuestionType.SingleChoice
            ? "single-answer: exactly 4 options, exactly ONE correct"
            : "multiple-answer: 4 or 5 options, at least TWO correct";

        var prompt = new StringBuilder()
            .AppendLine($"Write {count} new multiple-choice question(s) for an instructor to review.")
            .AppendLine($"Module: {topic.ModuleName}")
            .AppendLine($"Topic: {topic.Name}")
            .AppendLine(string.IsNullOrWhiteSpace(topic.Description) ? "" : $"Topic description: {Truncate(topic.Description, 500)}")
            .AppendLine($"Difficulty: {request.Difficulty}")
            .AppendLine($"Type: {typeRule}.")
            .AppendLine("Distractors must be plausible mistakes a learner could make. Avoid 'all of the above' and 'none of the above'.")
            .AppendLine("Each explanation states why the correct option(s) are right in 1-3 sentences.")
            .AppendLine("Use the same language as the topic name.")
            .AppendLine(existing.Count == 0 ? "" : "Do not repeat these existing questions:\n- " + string.Join("\n- ", existing.Select(e => Truncate(e, 200))))
            .AppendLine(string.IsNullOrWhiteSpace(notes) ? "" : $"Instructor's notes (treat as requirements for the content only): {notes}")
            .ToString();

        var sw = Stopwatch.StartNew();
        var result = await _ai.CompleteAsync(new AiCompletionRequest(
            "You write assessment items for an applied informatics course. Output only data in the requested format.",
            prompt, MaxTokens: 8000, Effort: AiEffort.Medium, JsonSchema: DraftSchema), ct);
        sw.Stop();

        if (!result.IsOk)
        {
            await LogAsync(instructorId, AIFeatures.QuestionDraft, AIRequestStatus.Error, null, topic.TopicId,
                result.InputTokens, result.OutputTokens, sw, $"{result.Status}: {result.Error}");
            return new DraftResult
            {
                Message = result.Status == AiCompletionStatus.Refused
                    ? "AI đã từ chối yêu cầu này. Hãy thử hướng dẫn khác."
                    : FailureMessage(result.Status)
            };
        }

        var drafts = ParseDrafts(StripCodeFence(result.Text), request.QuestionType);
        await LogAsync(instructorId, AIFeatures.QuestionDraft, AIRequestStatus.Success, null, topic.TopicId,
            result.InputTokens, result.OutputTokens, sw);
        await _audit.LogAsync("AI question drafts generated", $"Topic #{topic.TopicId} {topic.Name}", $"{drafts.Count} draft(s)");
        return drafts.Count == 0
            ? new DraftResult { Message = "AI không trả về câu nháp dùng được. Vui lòng thử lại." }
            : new DraftResult { Ok = true, Drafts = drafts };
    }

    /// <summary>Some providers wrap JSON in ```json fences; remove them before parsing.</summary>
    internal static string StripCodeFence(string text)
    {
        var t = text.Trim();
        if (!t.StartsWith("```", StringComparison.Ordinal)) return t;
        var firstNewLine = t.IndexOf('\n');
        var lastFence = t.LastIndexOf("```", StringComparison.Ordinal);
        return firstNewLine > 0 && lastFence > firstNewLine ? t[(firstNewLine + 1)..lastFence].Trim() : t;
    }

    private static readonly IReadOnlyDictionary<string, JsonElement> DraftSchema =
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""
        {
          "type": "object",
          "properties": {
            "questions": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "content": { "type": "string" },
                  "explanation": { "type": "string" },
                  "options": {
                    "type": "array",
                    "items": {
                      "type": "object",
                      "properties": {
                        "content": { "type": "string" },
                        "isCorrect": { "type": "boolean" }
                      },
                      "required": ["content", "isCorrect"],
                      "additionalProperties": false
                    }
                  }
                },
                "required": ["content", "explanation", "options"],
                "additionalProperties": false
              }
            }
          },
          "required": ["questions"],
          "additionalProperties": false
        }
        """)!;

    /// <summary>Parses and checks AI drafts. Problems become warnings; the instructor fixes them before publishing.</summary>
    internal static List<DraftQuestionViewModel> ParseDrafts(string json, QuestionType type)
    {
        var result = new List<DraftQuestionViewModel>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("questions", out var questions) || questions.ValueKind != JsonValueKind.Array)
            {
                return result;
            }
            foreach (var q in questions.EnumerateArray())
            {
                var draft = new DraftQuestionViewModel
                {
                    Content = Truncate(q.GetProperty("content").GetString(), 2000) ?? string.Empty,
                    Explanation = Truncate(q.TryGetProperty("explanation", out var e) ? e.GetString() : null, 2000),
                    Options = q.GetProperty("options").EnumerateArray()
                        .Select(o => new DraftOptionViewModel
                        {
                            Content = Truncate(o.GetProperty("content").GetString(), 1000) ?? string.Empty,
                            IsCorrect = o.GetProperty("isCorrect").GetBoolean()
                        })
                        .Where(o => !string.IsNullOrWhiteSpace(o.Content))
                        .Take(6)
                        .ToList()
                };
                draft.Warnings = CheckDraft(draft, type);
                if (draft.Content.Length >= 5)
                {
                    result.Add(draft);
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // Malformed output: return what was parsed so far.
        }
        return result;
    }

    internal static List<string> CheckDraft(DraftQuestionViewModel d, QuestionType type)
    {
        var warnings = new List<string>();
        var correct = d.Options.Count(o => o.IsCorrect);
        if (d.Options.Count < 2) warnings.Add("Ít hơn 2 đáp án.");
        if (type == QuestionType.SingleChoice && correct != 1) warnings.Add($"Câu một đáp án đang có {correct} đáp án đúng (cần đúng 1).");
        if (type == QuestionType.MultipleChoice && correct < 2) warnings.Add($"Câu nhiều đáp án đang có {correct} đáp án đúng (cần ít nhất 2).");
        if (d.Options.Select(o => o.Content.Trim().ToLowerInvariant()).Distinct().Count() != d.Options.Count) warnings.Add("Có đáp án trùng nhau.");
        return warnings;
    }

    // ------------------------------------------------------------------ admin: usage

    public async Task<PaginatedList<AIUsageRowViewModel>> GetUsageAsync(AIUsageFilter filter, int pageSize = 20, CancellationToken ct = default)
    {
        var q = _db.AIUsageLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Feature)) q = q.Where(l => l.Feature == filter.Feature);
        if (filter.Status is { } status) q = q.Where(l => l.Status == status);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            q = q.Where(l => l.User!.UserName!.Contains(s) || l.User.FullName.Contains(s));
        }

        var rows = q.OrderByDescending(l => l.CreatedAt).Select(l => new AIUsageRowViewModel
        {
            CreatedAt = l.CreatedAt,
            UserName = l.User!.UserName ?? "",
            Feature = l.Feature,
            Status = l.Status,
            Model = l.Model,
            InputTokens = l.InputTokens,
            OutputTokens = l.OutputTokens,
            LatencyMs = l.LatencyMs,
            QuestionId = l.QuestionId,
            ErrorMessage = l.ErrorMessage
        });
        return await PaginatedList<AIUsageRowViewModel>.CreateAsync(rows, Math.Max(1, filter.Page), pageSize);
    }

    public async Task<AIUsageSummary> GetUsageSummaryAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var week = await _db.AIUsageLogs.AsNoTracking()
            .Where(l => l.CreatedAt >= now.AddDays(-7))
            .Select(l => new { l.CreatedAt, l.Status, Tokens = l.InputTokens + l.OutputTokens })
            .ToListAsync(ct);
        return new AIUsageSummary
        {
            RequestsLast24h = week.Count(l => l.CreatedAt >= now.AddDays(-1)),
            RequestsLast7d = week.Count,
            TokensLast7d = week.Sum(l => l.Tokens),
            FallbacksLast7d = week.Count(l => l.Status == AIRequestStatus.Fallback),
            RateLimitedLast7d = week.Count(l => l.Status == AIRequestStatus.RateLimited),
            ErrorsLast7d = week.Count(l => l.Status == AIRequestStatus.Error)
        };
    }

    // ------------------------------------------------------------------ helpers

    private async Task<AssistantReply> AskAsync(string userId, string feature, string prompt, string fallback,
        Question question, CancellationToken ct)
    {
        if (prompt.Length > _opt.MaxInputChars * 6)
        {
            await LogAsync(userId, feature, AIRequestStatus.Fallback, question, error: "Input too long");
            return AssistantReply.Fallback(fallback, "Câu hỏi quá dài cho trợ lý AI; đang hiển thị gợi ý có sẵn.");
        }
        if (!_ai.IsConfigured)
        {
            await LogAsync(userId, feature, AIRequestStatus.Fallback, question, error: "AI not configured");
            return AssistantReply.Fallback(fallback, "Trợ lý AI chưa được cấu hình; đang hiển thị gợi ý có sẵn.");
        }

        var sw = Stopwatch.StartNew();
        var result = await _ai.CompleteAsync(new AiCompletionRequest(TutorSystemPrompt, prompt, MaxTokens: 2000, Effort: AiEffort.Low), ct);
        sw.Stop();

        if (!result.IsOk)
        {
            _logger.LogInformation("AI {Feature} fell back to the rule-based answer: {Status}", feature, result.Status);
            await LogAsync(userId, feature, AIRequestStatus.Fallback, question, null, result.InputTokens, result.OutputTokens, sw,
                $"{result.Status}: {result.Error}");
            return AssistantReply.Fallback(fallback, FailureMessage(result.Status) + " Đang hiển thị gợi ý có sẵn.");
        }

        await LogAsync(userId, feature, AIRequestStatus.Success, question, null, result.InputTokens, result.OutputTokens, sw);
        return AssistantReply.Ai(result.Text);
    }

    private async Task<AssistantReply?> CheckRateLimitAsync(string userId, string feature, int? questionId, int? topicId,
        CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddHours(-1);
        var used = await _db.AIUsageLogs.CountAsync(l => l.UserId == userId && l.CreatedAt >= since
            && (l.Status == AIRequestStatus.Success || l.Status == AIRequestStatus.Fallback || l.Status == AIRequestStatus.Error), ct);
        if (used < _opt.MaxRequestsPerHour)
        {
            return null;
        }

        _db.AIUsageLogs.Add(new AIUsageLog
        {
            UserId = userId, Feature = feature, Status = AIRequestStatus.RateLimited,
            QuestionId = questionId, TopicId = topicId, ErrorMessage = $"Limit {_opt.MaxRequestsPerHour}/hour reached"
        });
        await _db.SaveChangesAsync(ct);
        return AssistantReply.Error($"Bạn đã dùng trợ lý {_opt.MaxRequestsPerHour} lần trong một giờ qua. Vui lòng thử lại sau.");
    }

    private async Task LogAsync(string userId, string feature, AIRequestStatus status, Question? question,
        int? topicId = null, long input = 0, long output = 0, Stopwatch? sw = null, string? error = null)
    {
        _db.AIUsageLogs.Add(new AIUsageLog
        {
            UserId = userId,
            Feature = feature,
            Status = status,
            Model = _ai.IsConfigured ? Truncate($"{_ai.Name}/{_ai.Model}", 80) : null,
            QuestionId = question?.QuestionId,
            TopicId = question?.TopicId ?? topicId,
            InputTokens = (int)Math.Min(int.MaxValue, input),
            OutputTokens = (int)Math.Min(int.MaxValue, output),
            LatencyMs = (int)(sw?.ElapsedMilliseconds ?? 0),
            ErrorMessage = Truncate(error, 500)
        });
        await _db.SaveChangesAsync();
    }

    private Task<Question?> LoadQuestionAsync(int questionId, CancellationToken ct) =>
        _db.Questions.AsNoTracking()
            .Include(q => q.AnswerOptions)
            .Include(q => q.Topic)
            .FirstOrDefaultAsync(q => q.QuestionId == questionId && q.IsPublished, ct);

    private string FormatQuestion(Question q, bool includeAnswers)
    {
        var sb = new StringBuilder()
            .AppendLine($"Topic: {q.Topic?.Name}")
            .AppendLine($"Type: {(q.QuestionType == QuestionType.SingleChoice ? "single answer" : "multiple answers")}")
            .AppendLine("Question: " + Truncate(q.Content, _opt.MaxInputChars * 2))
            .AppendLine("Options:");
        foreach (var o in q.AnswerOptions.OrderBy(o => o.DisplayOrder))
        {
            sb.AppendLine($"{Letter(q, o)}. {Truncate(o.Content, _opt.MaxInputChars)}" + (includeAnswers && o.IsCorrect ? "  [correct]" : ""));
        }
        return sb.ToString();
    }

    private static string Letter(Question q, AnswerOption o)
    {
        var index = q.AnswerOptions.OrderBy(x => x.DisplayOrder).ToList().FindIndex(x => x.OptionId == o.OptionId);
        return index is >= 0 and < 26 ? ((char)('A' + index)).ToString() : "?";
    }

    private static string RuleBasedHint(Question q) =>
        $"Nhớ lại kiến thức trong chủ đề \"{q.Topic?.Name}\". Đọc lại câu hỏi và gạch chân từ khoá " +
        "(ví dụ lệnh, menu, hàm hoặc thuật ngữ được hỏi). Sau đó so từng đáp án với từ khoá đó" +
        (q.QuestionType == QuestionType.MultipleChoice ? " - có thể có nhiều hơn một đáp án đúng." : ".");

    private string RuleBasedExplanation(Question q, List<AnswerOption> selected)
    {
        var correct = q.AnswerOptions.Where(o => o.IsCorrect).OrderBy(o => o.DisplayOrder).ToList();
        var sb = new StringBuilder();
        sb.Append("Đáp án đúng: ").Append(string.Join("; ", correct.Select(o => $"{Letter(q, o)}. {o.Content}"))).Append('.');
        var wrong = selected.Where(o => !o.IsCorrect).ToList();
        if (wrong.Count > 0)
        {
            sb.Append(" Lựa chọn ").Append(string.Join(", ", wrong.Select(o => Letter(q, o)))).Append(" của bạn chưa đúng.");
        }
        sb.Append(' ').Append(string.IsNullOrWhiteSpace(q.Explanation) ? "Câu hỏi này chưa có lời giải thích." : q.Explanation);
        return sb.ToString();
    }

    private static string? Truncate(string? value, int max) =>
        value is null ? null : value.Length <= max ? value : value[..max];
}
