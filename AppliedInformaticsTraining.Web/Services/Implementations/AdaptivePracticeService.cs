using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Progress;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>
/// Transparent, rule-based adaptive practice (Member 5).
/// Priority of a topic: weak topics first (lower recent accuracy = higher priority), then topics in progress,
/// then topics not started yet. Inside a topic: questions answered wrongly before, then unseen questions,
/// then questions not answered correctly in the last 7 days.
/// </summary>
public class AdaptivePracticeService(ApplicationDbContext db, IOptions<ProgressOptions> options) : IAdaptivePracticeService
{
    private readonly ProgressOptions _opt = options.Value;

    public async Task<RecommendationViewModel> GetRecommendationsAsync(string learnerId, int questionsPerTopic = 5,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var topics = await db.Topics.AsNoTracking()
            .Where(t => t.IsActive && t.Module != null && t.Module.IsActive)
            .Select(t => new
            {
                t.TopicId,
                t.Name,
                ModuleName = t.Module!.Name,
                Published = db.Questions.Count(q => q.TopicId == t.TopicId && q.IsPublished)
            })
            .Where(t => t.Published > 0)
            .ToListAsync(ct);

        var progress = await db.LearnerTopicProgress.AsNoTracking()
            .Where(p => p.LearnerId == learnerId)
            .ToDictionaryAsync(p => p.TopicId, ct);

        var recommendations = new List<TopicRecommendation>();
        foreach (var t in topics)
        {
            progress.TryGetValue(t.TopicId, out var p);
            var answered = p?.AnsweredCount ?? 0;
            var status = ProgressMath.Status(answered + (p?.PracticalCount ?? 0), answered,
                p?.RecentAccuracy ?? 0, p?.IsCompleted ?? false, _opt);

            var rec = new TopicRecommendation
            {
                TopicId = t.TopicId,
                TopicName = t.Name,
                ModuleName = t.ModuleName,
                Status = status,
                RecentAccuracy = p is null ? null : p.RecentAccuracy,
                AnsweredCount = answered,
                PublishedQuestions = t.Published
            };

            switch (status)
            {
                case TopicStatus.Weak:
                    rec.Reason = $"Recent accuracy {p!.RecentAccuracy:0.#}% is below the {_opt.WeakAccuracy:0.#}% target.";
                    rec.Priority = 300 + (_opt.WeakAccuracy - p.RecentAccuracy);
                    break;
                case TopicStatus.InProgress when answered < _opt.MinAnswersForCompletion:
                    rec.Reason = $"Answer {_opt.MinAnswersForCompletion - answered} more question(s) to be able to complete this topic.";
                    rec.Priority = 200 + answered;
                    break;
                case TopicStatus.InProgress:
                    rec.Reason = $"Accuracy {p!.Accuracy:0.#}% - reach {_opt.CompletionAccuracy:0.#}% to complete the topic.";
                    rec.Priority = 150 + (_opt.CompletionAccuracy - p.Accuracy);
                    break;
                case TopicStatus.NotStarted:
                    rec.Reason = "Not practised yet.";
                    rec.Priority = 100;
                    break;
                default:
                    continue; // completed topics are not recommended
            }
            recommendations.Add(rec);
        }

        recommendations = recommendations.OrderByDescending(r => r.Priority).ThenBy(r => r.TopicName).ToList();

        if (questionsPerTopic > 0)
        {
            foreach (var rec in recommendations.Take(5))
            {
                rec.Questions = await PickQuestionsAsync(learnerId, rec.TopicId, questionsPerTopic, now, ct);
            }
        }

        var dueReviews = await db.ReviewItems.AsNoTracking()
            .Where(r => r.LearnerId == learnerId && !r.IsMastered && r.DueAt <= now
                        && r.Question != null && r.Question.IsPublished)
            .OrderBy(r => r.DueAt)
            .Select(r => new ReviewQuestionRow
            {
                ReviewItemId = r.ReviewItemId,
                QuestionId = r.QuestionId,
                Content = r.Question!.Content,
                TopicName = r.Question.Topic!.Name,
                DueAt = r.DueAt,
                WrongCount = r.WrongCount,
                IntervalDays = r.IntervalDays
            })
            .Take(50)
            .ToListAsync(ct);

        var upcoming = await db.ReviewItems.CountAsync(r => r.LearnerId == learnerId && !r.IsMastered && r.DueAt > now, ct);

        return new RecommendationViewModel
        {
            Topics = recommendations,
            DueReviews = dueReviews,
            UpcomingReviews = upcoming,
            WeakAccuracy = _opt.WeakAccuracy,
            RecentWindow = _opt.RecentWindow
        };
    }

    public async Task<IReadOnlyList<int>> GetAdaptiveQuestionIdsAsync(string learnerId, int count = 10, CancellationToken ct = default)
    {
        count = Math.Clamp(count, 1, 50);
        var rec = await GetRecommendationsAsync(learnerId, count, ct);

        var ids = new List<int>();
        var seen = new HashSet<int>();
        foreach (var id in rec.DueReviews.Select(r => r.QuestionId))
        {
            if (ids.Count < count && seen.Add(id)) ids.Add(id);
        }
        // Round-robin over the recommended topics so one topic does not take the whole set.
        var queues = rec.Topics.Where(t => t.Questions.Count > 0).Select(t => new Queue<int>(t.Questions.Select(q => q.QuestionId))).ToList();
        while (ids.Count < count && queues.Any(q => q.Count > 0))
        {
            foreach (var q in queues.Where(q => q.Count > 0))
            {
                var id = q.Dequeue();
                if (seen.Add(id)) ids.Add(id);
                if (ids.Count >= count) break;
            }
        }
        return ids;
    }

    private async Task<List<RecommendedQuestion>> PickQuestionsAsync(string learnerId, int topicId, int take,
        DateTime now, CancellationToken ct)
    {
        var history = await db.LearningActivities.AsNoTracking()
            .Where(a => a.LearnerId == learnerId && a.TopicId == topicId && a.QuestionId != null)
            .GroupBy(a => a.QuestionId!.Value)
            .Select(g => new
            {
                QuestionId = g.Key,
                Wrong = g.Count(a => a.IsCorrect == false),
                LastCorrect = g.Where(a => a.IsCorrect == true).Max(a => (DateTime?)a.OccurredAt)
            })
            .ToDictionaryAsync(x => x.QuestionId, ct);

        var candidates = await db.Questions.AsNoTracking()
            .Where(q => q.TopicId == topicId && q.IsPublished)
            .Select(q => new { q.QuestionId, q.Content, q.Difficulty })
            .ToListAsync(ct);

        return candidates
            .Select(q =>
            {
                history.TryGetValue(q.QuestionId, out var h);
                var recentlyCorrect = h?.LastCorrect is { } last && last > now.AddDays(-7);
                // 0 = previously wrong and not fixed recently, 1 = never seen, 2 = seen, 3 = correct this week
                var rank = h is null ? 1 : recentlyCorrect ? 3 : h.Wrong > 0 ? 0 : 2;
                return new { q, rank, wrong = h?.Wrong ?? 0 };
            })
            .OrderBy(x => x.rank).ThenByDescending(x => x.wrong).ThenBy(x => x.q.Difficulty).ThenBy(_ => Random.Shared.Next())
            .Take(take)
            .Select(x => new RecommendedQuestion
            {
                QuestionId = x.q.QuestionId,
                Content = x.q.Content,
                Difficulty = x.q.Difficulty,
                PreviouslyWrong = x.wrong > 0
            })
            .ToList();
    }
}
