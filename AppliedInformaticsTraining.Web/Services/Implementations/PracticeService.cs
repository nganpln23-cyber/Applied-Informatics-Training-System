using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Practice;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>Practice mode (Member 3). Questions are graded one by one on the server and recorded in progress (Member 5).</summary>
public class PracticeService(
    ApplicationDbContext db,
    IGradingService grading,
    IProgressService progress,
    IAdaptivePracticeService adaptive,
    IClassAccessService classAccess,
    IOptions<ExamOptions> options) : IPracticeService
{
    public const int MaxSetSize = 50;

    private IQueryable<Question> Practicable() =>
        db.Questions.AsNoTracking().Where(q => q.IsPublished
                                               && q.Topic!.IsActive
                                               && q.Topic.Module!.IsActive
                                               && q.AnswerOptions.Count >= 2
                                               && q.AnswerOptions.Any(o => o.IsCorrect));

    /// <summary>Modules of the classes the learner may still work in (enrolled, class and enrollment not locked).</summary>
    private IQueryable<int> AllowedModuleIds(string learnerId)
    {
        var writable = classAccess.WritableClassIds(learnerId);
        return db.Classes.Where(c => writable.Contains(c.ClassId)).Select(c => c.ModuleId);
    }

    /// <summary>Theory review is limited to the modules of the learner's open classes.</summary>
    private IQueryable<Question> Practicable(string learnerId)
    {
        var modules = AllowedModuleIds(learnerId);
        return Practicable().Where(q => modules.Contains(q.Topic!.ModuleId));
    }

    public async Task<PracticeCatalogViewModel> GetCatalogAsync(string learnerId, CancellationToken ct = default)
    {
        var modules = await db.Modules.AsNoTracking()
            .Where(m => m.IsActive && AllowedModuleIds(learnerId).Contains(m.ModuleId))
            .OrderBy(m => m.Name)
            .Select(m => new
            {
                m.ModuleId, m.Name, m.Description,
                Topics = m.Topics.Where(t => t.IsActive).OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name)
                    .Select(t => new { t.TopicId, t.Name }).ToList()
            })
            .ToListAsync(ct);

        var counts = await Practicable(learnerId).GroupBy(q => q.TopicId)
            .Select(g => new { TopicId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TopicId, x => x.Count, ct);

        var mine = await db.LearnerTopicProgress.AsNoTracking()
            .Where(p => p.LearnerId == learnerId)
            .Select(p => new { p.TopicId, p.Accuracy, p.AnsweredCount })
            .ToDictionaryAsync(p => p.TopicId, ct);

        var dueReviews = await db.ReviewItems.AsNoTracking()
            .CountAsync(r => r.LearnerId == learnerId && !r.IsMastered && r.DueAt <= DateTime.UtcNow, ct);

        return new PracticeCatalogViewModel
        {
            DueReviews = dueReviews,
            DefaultSetSize = Math.Clamp(options.Value.PracticeSetSize, 1, MaxSetSize),
            Modules = modules.Select(m => new PracticeModuleItem(m.ModuleId, m.Name, m.Description,
                m.Topics.Select(t =>
                {
                    var p = mine.GetValueOrDefault(t.TopicId);
                    return new PracticeTopicItem(t.TopicId, t.Name, counts.GetValueOrDefault(t.TopicId),
                        p is null || p.AnsweredCount == 0 ? null : p.Accuracy, p?.AnsweredCount ?? 0);
                }).ToList())).ToList()
        };
    }

    public async Task<PracticeSessionViewModel> BuildSessionAsync(string learnerId, string? mode, int? topicId, int? moduleId,
        int count, CancellationToken ct = default)
    {
        count = Math.Clamp(count <= 0 ? options.Value.PracticeSetSize : count, 1, MaxSetSize);
        mode = (mode ?? "topic").ToLowerInvariant();

        List<int> ids;
        string title;
        if (mode == "review")
        {
            // Member 5's adaptive set: due reviews first, then weak topics, then unseen questions.
            var adaptiveIds = await adaptive.GetAdaptiveQuestionIdsAsync(learnerId, count, ct);
            var allowed = await Practicable(learnerId).Where(q => adaptiveIds.Contains(q.QuestionId)).Select(q => q.QuestionId).ToListAsync(ct);
            ids = adaptiveIds.Where(allowed.Contains).ToList();
            title = "Luyện tập được gợi ý";
        }
        else if (mode == "mixed")
        {
            title = "Luyện tổng hợp Word, Excel, PowerPoint";
            ids = await RandomIdsAsync(Practicable(learnerId), count, ct);
        }
        else if (mode == "module" && moduleId is { } mid)
        {
            title = await db.Modules.Where(m => m.ModuleId == mid).Select(m => m.Name).FirstOrDefaultAsync(ct) ?? "Module";
            ids = await RandomIdsAsync(Practicable(learnerId).Where(q => q.Topic!.ModuleId == mid), count, ct);
        }
        else if (topicId is { } tid)
        {
            mode = "topic";
            title = await db.Topics.Where(t => t.TopicId == tid).Select(t => t.Module!.Name + " / " + t.Name).FirstOrDefaultAsync(ct)
                    ?? "Topic";
            ids = await RandomIdsAsync(Practicable(learnerId).Where(q => q.TopicId == tid), count, ct);
        }
        else
        {
            return new PracticeSessionViewModel { Mode = mode, Title = "Practice", Count = count };
        }

        var questions = await Practicable(learnerId)
            .Where(q => ids.Contains(q.QuestionId))
            .Select(q => new
            {
                q.QuestionId, TopicName = q.Topic!.Name, q.Difficulty, q.QuestionType, q.Content, q.ImagePath,
                // Only id + text: IsCorrect is never sent to the browser before the learner answers.
                Options = q.AnswerOptions.OrderBy(o => o.DisplayOrder).Select(o => new PracticeOptionItem(o.OptionId, o.Content)).ToList()
            })
            .ToListAsync(ct);

        var byId = questions.ToDictionary(q => q.QuestionId);
        return new PracticeSessionViewModel
        {
            Mode = mode,
            Title = title,
            TopicId = topicId,
            ModuleId = moduleId,
            Count = count,
            Questions = ids.Where(byId.ContainsKey).Select(id =>
            {
                var q = byId[id];
                return new PracticeQuestionItem(q.QuestionId, q.TopicName, q.Difficulty, q.QuestionType, q.Content, q.ImagePath, q.Options);
            }).ToList()
        };
    }

    private static async Task<List<int>> RandomIdsAsync(IQueryable<Question> query, int count, CancellationToken ct)
    {
        var all = await query.Select(q => q.QuestionId).ToArrayAsync(ct);
        Random.Shared.Shuffle(all);
        return all.Take(count).ToList();
    }

    public async Task<PracticeAnswerResult> CheckAnswerAsync(string learnerId, PracticeAnswerRequest request, CancellationToken ct = default)
    {
        var selected = (request.SelectedOptionIds ?? []).Distinct().ToList();
        if (selected.Count == 0)
        {
            return new PracticeAnswerResult(false, "Hãy chọn đáp án trước.", false, [], [], null);
        }

        var question = await Practicable(learnerId)
            .Where(q => q.QuestionId == request.QuestionId)
            .Select(q => new
            {
                q.QuestionId, q.QuestionType, q.Explanation,
                Options = q.AnswerOptions.Select(o => new { o.OptionId, o.IsCorrect }).ToList()
            })
            .FirstOrDefaultAsync(ct);
        if (question is null)
        {
            return new PracticeAnswerResult(false, "Câu hỏi này không còn tồn tại.", false, [], [], null);
        }

        var optionIds = question.Options.Select(o => o.OptionId).ToHashSet();
        if (selected.Any(id => !optionIds.Contains(id)))
        {
            return new PracticeAnswerResult(false, "Đáp án không hợp lệ.", false, [], [], null);
        }
        if (question.QuestionType == QuestionType.SingleChoice && selected.Count > 1)
        {
            return new PracticeAnswerResult(false, "Chỉ được chọn một đáp án.", false, [], [], null);
        }

        var correct = question.Options.Where(o => o.IsCorrect).Select(o => o.OptionId).ToList();
        var isCorrect = grading.IsCorrect(question.QuestionType, correct, selected);

        var seconds = request.Seconds is { } s ? Math.Clamp(s, 0, 3600) : (int?)null;
        await progress.RecordQuestionResultsAsync(learnerId, LearningActivitySource.Practice,
            [new QuestionResultInput(question.QuestionId, isCorrect, seconds)], ct: ct);

        return new PracticeAnswerResult(true, null, isCorrect, correct, selected,
            string.IsNullOrWhiteSpace(question.Explanation) ? null : question.Explanation);
    }
}
