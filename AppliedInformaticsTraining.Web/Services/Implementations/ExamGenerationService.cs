using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>Exam matrix validation and random question-set generation (Member 3).</summary>
public class ExamGenerationService(ApplicationDbContext db) : IExamGenerationService
{
    /// <summary>Published questions in active topics/modules with at least 2 options and at least 1 correct option.</summary>
    private IQueryable<Question> EligibleQuestions() =>
        db.Questions.AsNoTracking().Where(q => q.IsPublished
                                               && q.Topic!.IsActive
                                               && q.Topic.Module!.IsActive
                                               && q.AnswerOptions.Count >= 2
                                               && q.AnswerOptions.Any(o => o.IsCorrect));

    public async Task<IReadOnlyDictionary<int, TopicAvailability>> GetAvailabilityAsync(IEnumerable<int>? topicIds = null,
        CancellationToken ct = default)
    {
        var query = EligibleQuestions();
        if (topicIds is not null)
        {
            var ids = topicIds.Distinct().ToList();
            query = query.Where(q => ids.Contains(q.TopicId));
        }

        var rows = await query
            .GroupBy(q => new { q.TopicId, q.Difficulty })
            .Select(g => new { g.Key.TopicId, g.Key.Difficulty, Count = g.Count() })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.TopicId).ToDictionary(
            g => g.Key,
            g => new TopicAvailability(g.Key,
                g.Where(r => r.Difficulty == QuestionDifficulty.Easy).Sum(r => r.Count),
                g.Where(r => r.Difficulty == QuestionDifficulty.Medium).Sum(r => r.Count),
                g.Where(r => r.Difficulty == QuestionDifficulty.Hard).Sum(r => r.Count)));
    }

    public async Task<OperationResult> ValidateMatrixAsync(IReadOnlyCollection<ExamRuleSpec> rules, bool requireAvailability = true,
        CancellationToken ct = default)
    {
        if (rules.Count == 0)
        {
            return OperationResult.Fail("Rules", "Hãy thêm ít nhất một dòng chủ đề vào ma trận đề thi.");
        }
        if (rules.Any(r => r.QuestionCount < 1 || r.QuestionCount > 200))
        {
            return OperationResult.Fail("Rules", "Mỗi dòng cần từ 1 đến 200 câu hỏi.");
        }

        var total = rules.Sum(r => r.QuestionCount);
        if (total > 200)
        {
            return OperationResult.Fail("Rules", $"Đề thi có {total} câu; tối đa là 200 câu.");
        }

        var duplicate = rules.GroupBy(r => (r.TopicId, r.Difficulty)).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            return OperationResult.Fail("Rules", "Cùng một chủ đề và độ khó xuất hiện ở nhiều dòng. Hãy gộp lại thành một dòng.");
        }

        var topicIds = rules.Select(r => r.TopicId).Distinct().ToList();
        var topics = await db.Topics.AsNoTracking()
            .Where(t => topicIds.Contains(t.TopicId))
            .Select(t => new { t.TopicId, t.Name, t.IsActive, ModuleActive = t.Module!.IsActive })
            .ToDictionaryAsync(t => t.TopicId, ct);

        foreach (var id in topicIds)
        {
            if (!topics.TryGetValue(id, out var t))
            {
                return OperationResult.Fail("Rules", "Một trong các chủ đề đã chọn không còn tồn tại.");
            }
            if (!t.IsActive || !t.ModuleActive)
            {
                return OperationResult.Fail("Rules", $"Chủ đề \"{t.Name}\" hoặc môn học của nó đang ngừng hoạt động.");
            }
        }

        if (!requireAvailability)
        {
            return OperationResult.Ok();
        }

        var available = await GetAvailabilityAsync(topicIds, ct);
        foreach (var group in rules.GroupBy(r => r.TopicId))
        {
            var name = topics[group.Key].Name;
            var avail = available.GetValueOrDefault(group.Key) ?? new TopicAvailability(group.Key, 0, 0, 0);

            foreach (var rule in group.Where(r => r.Difficulty is not null))
            {
                var have = avail.For(rule.Difficulty);
                if (rule.QuestionCount > have)
                {
                    return OperationResult.Fail("Rules",
                        $"Chủ đề \"{name}\" chỉ có {have} câu hỏi mức {rule.Difficulty.ToDisplay()} đã xuất bản; ma trận cần {rule.QuestionCount} câu.");
                }
            }

            // "Any difficulty" rules take what the specific rules of the same topic leave over.
            var specific = group.Where(r => r.Difficulty is not null).Sum(r => r.QuestionCount);
            var any = group.Where(r => r.Difficulty is null).Sum(r => r.QuestionCount);
            if (specific + any > avail.Total)
            {
                return OperationResult.Fail("Rules",
                    $"Chủ đề \"{name}\" chỉ có {avail.Total} câu hỏi đã xuất bản; ma trận cần {specific + any} câu.");
            }
        }

        return OperationResult.Ok();
    }

    public async Task<OperationResult> ValidateManualAsync(IReadOnlyCollection<int> questionIds, bool requireEligible = true,
        CancellationToken ct = default)
    {
        var ids = questionIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return OperationResult.Fail("QuestionIds", "Hãy chọn ít nhất một câu hỏi.");
        }
        if (ids.Count > 200)
        {
            return OperationResult.Fail("QuestionIds", $"Đã chọn {ids.Count} câu; tối đa là 200 câu.");
        }

        var existing = await db.Questions.AsNoTracking().CountAsync(q => ids.Contains(q.QuestionId), ct);
        if (existing != ids.Count)
        {
            return OperationResult.Fail("QuestionIds", "Một số câu hỏi đã chọn không còn tồn tại.");
        }
        if (!requireEligible)
        {
            return OperationResult.Ok();
        }

        var eligible = await EligibleQuestions().CountAsync(q => ids.Contains(q.QuestionId), ct);
        return eligible == ids.Count
            ? OperationResult.Ok()
            : OperationResult.Fail("QuestionIds",
                $"{ids.Count - eligible} câu hỏi đã chọn chưa xuất bản, thiếu đáp án hoặc thuộc chủ đề đang ngừng hoạt động.");
    }

    public async Task<IReadOnlyList<ViewModels.Exams.QuestionPickItem>> GetPickableQuestionsAsync(CancellationToken ct = default) =>
        await EligibleQuestions()
            .OrderBy(q => q.Topic!.Module!.Name).ThenBy(q => q.Topic!.DisplayOrder).ThenBy(q => q.QuestionId)
            .Select(q => new ViewModels.Exams.QuestionPickItem(q.QuestionId, q.TopicId,
                q.Topic!.Module!.Name + " / " + q.Topic.Name, q.Content, q.Difficulty))
            .ToListAsync(ct);

    public async Task<(OperationResult Result, List<AttemptQuestion> Questions)> GenerateAsync(Exam exam, CancellationToken ct = default)
    {
        var picked = new List<int>();
        if (exam.SelectionMode == ExamSelectionMode.Manual)
        {
            // Fixed question list picked by hand; the order is kept unless the exam shuffles questions.
            picked = exam.Questions.OrderBy(q => q.DisplayOrder).Select(q => q.QuestionId).ToList();
            var manual = await ValidateManualAsync(picked, ct: ct);
            if (!manual.Succeeded)
            {
                return (OperationResult.Fail("Hiện chưa thể tạo đề thi này: " + manual.Errors[0].Message
                                             + " Vui lòng liên hệ giảng viên."), []);
            }
            return (OperationResult.Ok(), await BuildSnapshotsAsync(exam, picked, keepOrder: true, ct));
        }

        var rules = exam.Rules.Select(r => new ExamRuleSpec(r.TopicId, r.Difficulty, r.QuestionCount)).ToList();
        var check = await ValidateMatrixAsync(rules, ct: ct);
        if (!check.Succeeded)
        {
            return (OperationResult.Fail("Hiện chưa thể tạo đề thi này: " + check.Errors[0].Message
                                         + " Vui lòng liên hệ giảng viên."), []);
        }

        var used = new HashSet<int>();

        // Specific difficulties first, so "any difficulty" rules cannot take the questions they need.
        foreach (var rule in rules.OrderBy(r => r.Difficulty is null ? 1 : 0))
        {
            var query = EligibleQuestions().Where(q => q.TopicId == rule.TopicId);
            if (rule.Difficulty is { } d)
            {
                query = query.Where(q => q.Difficulty == d);
            }

            var candidates = (await query.Select(q => q.QuestionId).ToListAsync(ct))
                .Where(id => !used.Contains(id))
                .ToArray();

            if (candidates.Length < rule.QuestionCount)
            {
                return (OperationResult.Fail("Không đủ câu hỏi đã xuất bản để tạo đề. Vui lòng liên hệ giảng viên."), []);
            }

            Random.Shared.Shuffle(candidates);
            foreach (var id in candidates.Take(rule.QuestionCount))
            {
                used.Add(id);
                picked.Add(id);
            }
        }

        return (OperationResult.Ok(), await BuildSnapshotsAsync(exam, picked, keepOrder: false, ct));
    }

    /// <summary>Copies the picked questions and their options into attempt snapshots, shuffling when the exam asks for it.</summary>
    private async Task<List<AttemptQuestion>> BuildSnapshotsAsync(Exam exam, List<int> picked, bool keepOrder, CancellationToken ct)
    {
        var questions = await db.Questions.AsNoTracking()
            .Where(q => picked.Contains(q.QuestionId))
            .Include(q => q.AnswerOptions)
            .ToDictionaryAsync(q => q.QuestionId, ct);

        var order = exam.ShuffleQuestions || keepOrder ? picked.ToArray() : picked.OrderBy(id => id).ToArray();
        if (exam.ShuffleQuestions)
        {
            Random.Shared.Shuffle(order);
        }

        var result = new List<AttemptQuestion>(order.Length);
        for (var i = 0; i < order.Length; i++)
        {
            var q = questions[order[i]];
            var options = q.AnswerOptions.OrderBy(o => o.DisplayOrder).ThenBy(o => o.OptionId).ToArray();
            if (exam.ShuffleOptions)
            {
                Random.Shared.Shuffle(options);
            }

            result.Add(new AttemptQuestion
            {
                QuestionId = q.QuestionId,
                TopicId = q.TopicId,
                DisplayOrder = i + 1,
                Content = q.Content,
                QuestionType = q.QuestionType,
                Difficulty = q.Difficulty,
                Explanation = q.Explanation,
                ImagePath = q.ImagePath,
                Options = options.Select((o, index) => new AttemptQuestionOption
                {
                    SourceOptionId = o.OptionId,
                    Content = o.Content,
                    IsCorrect = o.IsCorrect,
                    DisplayOrder = index + 1
                }).ToList()
            });
        }

        return result;
    }
}
