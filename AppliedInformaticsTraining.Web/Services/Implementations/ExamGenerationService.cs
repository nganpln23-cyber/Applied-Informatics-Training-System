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
            return OperationResult.Fail("Rules", "Add at least one topic rule to the exam matrix.");
        }
        if (rules.Any(r => r.QuestionCount < 1 || r.QuestionCount > 200))
        {
            return OperationResult.Fail("Rules", "Each rule needs between 1 and 200 questions.");
        }

        var total = rules.Sum(r => r.QuestionCount);
        if (total > 200)
        {
            return OperationResult.Fail("Rules", $"The exam has {total} questions; the maximum is 200.");
        }

        var duplicate = rules.GroupBy(r => (r.TopicId, r.Difficulty)).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            return OperationResult.Fail("Rules", "The same topic and difficulty appear in more than one rule. Merge them into one rule.");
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
                return OperationResult.Fail("Rules", "One of the selected topics no longer exists.");
            }
            if (!t.IsActive || !t.ModuleActive)
            {
                return OperationResult.Fail("Rules", $"Topic \"{t.Name}\" or its module is inactive.");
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
                        $"Topic \"{name}\" has only {have} published {rule.Difficulty} question(s); the matrix asks for {rule.QuestionCount}.");
                }
            }

            // "Any difficulty" rules take what the specific rules of the same topic leave over.
            var specific = group.Where(r => r.Difficulty is not null).Sum(r => r.QuestionCount);
            var any = group.Where(r => r.Difficulty is null).Sum(r => r.QuestionCount);
            if (specific + any > avail.Total)
            {
                return OperationResult.Fail("Rules",
                    $"Topic \"{name}\" has only {avail.Total} published question(s); the matrix asks for {specific + any}.");
            }
        }

        return OperationResult.Ok();
    }

    public async Task<(OperationResult Result, List<AttemptQuestion> Questions)> GenerateAsync(Exam exam, CancellationToken ct = default)
    {
        var rules = exam.Rules.Select(r => new ExamRuleSpec(r.TopicId, r.Difficulty, r.QuestionCount)).ToList();
        var check = await ValidateMatrixAsync(rules, ct: ct);
        if (!check.Succeeded)
        {
            return (OperationResult.Fail("This exam cannot be generated right now: " + check.Errors[0].Message
                                         + " Please contact your instructor."), []);
        }

        var used = new HashSet<int>();
        var picked = new List<int>();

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
                return (OperationResult.Fail("Not enough published questions to generate this exam. Please contact your instructor."), []);
            }

            Random.Shared.Shuffle(candidates);
            foreach (var id in candidates.Take(rule.QuestionCount))
            {
                used.Add(id);
                picked.Add(id);
            }
        }

        var questions = await db.Questions.AsNoTracking()
            .Where(q => picked.Contains(q.QuestionId))
            .Include(q => q.AnswerOptions)
            .ToDictionaryAsync(q => q.QuestionId, ct);

        var order = exam.ShuffleQuestions ? picked.ToArray() : picked.OrderBy(id => id).ToArray();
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

        return (OperationResult.Ok(), result);
    }
}
