using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Progress;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>Learner progress (Member 5). See <see cref="IProgressService"/> for the integration contract.</summary>
public class ProgressService(
    ApplicationDbContext db,
    IOptions<ProgressOptions> options,
    IAdaptivePracticeService adaptive,
    ILogger<ProgressService> logger) : IProgressService
{
    private readonly ProgressOptions _opt = options.Value;

    /// <summary>Review intervals in days after each correct review; after the last one the item is mastered.</summary>
    internal static readonly int[] ReviewIntervals = [1, 3, 7, 14];

    // ------------------------------------------------------------------ recording

    public async Task RecordQuestionResultsAsync(string learnerId, LearningActivitySource source,
        IReadOnlyCollection<QuestionResultInput> results, int? sourceRefId = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(learnerId);
        if (source == LearningActivitySource.Practical)
        {
            throw new ArgumentException("Use RecordPracticalResultAsync for practical submissions.", nameof(source));
        }
        if (results.Count == 0)
        {
            return;
        }

        var questionIds = results.Select(r => r.QuestionId).Distinct().ToList();
        var topicByQuestion = await db.Questions
            .Where(q => questionIds.Contains(q.QuestionId))
            .Select(q => new { q.QuestionId, q.TopicId })
            .ToDictionaryAsync(q => q.QuestionId, q => q.TopicId, ct);

        var missing = questionIds.Except(topicByQuestion.Keys).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"Mã câu hỏi không tồn tại: {string.Join(", ", missing)}");
        }

        var now = DateTime.UtcNow;
        foreach (var r in results)
        {
            db.LearningActivities.Add(new LearningActivity
            {
                LearnerId = learnerId,
                TopicId = topicByQuestion[r.QuestionId],
                QuestionId = r.QuestionId,
                Source = source,
                IsCorrect = r.IsCorrect,
                DurationSeconds = r.DurationSeconds is >= 0 ? r.DurationSeconds : null,
                SourceRefId = sourceRefId,
                OccurredAt = now
            });
        }

        await UpdateReviewScheduleAsync(learnerId, results, now, ct);
        await db.SaveChangesAsync(ct);

        foreach (var topicId in topicByQuestion.Values.Distinct())
        {
            await RecalculateTopicAsync(learnerId, topicId, ct);
        }
    }

    public async Task RecordPracticalResultAsync(string learnerId, int topicId, decimal score, decimal maxScore,
        int? submissionId = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(learnerId);
        if (maxScore <= 0 || score < 0 || score > maxScore)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Điểm phải nằm trong khoảng từ 0 đến điểm tối đa.");
        }

        // Re-grading the same submission replaces the earlier result instead of counting it twice.
        if (submissionId is not null)
        {
            var previous = await db.LearningActivities
                .Where(a => a.LearnerId == learnerId && a.Source == LearningActivitySource.Practical
                            && a.SourceRefId == submissionId)
                .ToListAsync(ct);
            db.LearningActivities.RemoveRange(previous);
        }

        db.LearningActivities.Add(new LearningActivity
        {
            LearnerId = learnerId,
            TopicId = topicId,
            Source = LearningActivitySource.Practical,
            Score = score,
            MaxScore = maxScore,
            SourceRefId = submissionId,
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await RecalculateTopicAsync(learnerId, topicId, ct);
    }

    private async Task UpdateReviewScheduleAsync(string learnerId, IEnumerable<QuestionResultInput> results,
        DateTime now, CancellationToken ct)
    {
        // The last result per question in this batch decides the schedule.
        var lastByQuestion = results.GroupBy(r => r.QuestionId).ToDictionary(g => g.Key, g => g.Last().IsCorrect);
        var ids = lastByQuestion.Keys.ToList();
        var items = await db.ReviewItems
            .Where(r => r.LearnerId == learnerId && ids.Contains(r.QuestionId))
            .ToDictionaryAsync(r => r.QuestionId, ct);

        foreach (var (questionId, correct) in lastByQuestion)
        {
            items.TryGetValue(questionId, out var item);
            if (!correct)
            {
                if (item is null)
                {
                    item = new ReviewItem { LearnerId = learnerId, QuestionId = questionId, CreatedAt = now };
                    db.ReviewItems.Add(item);
                }
                item.WrongCount++;
                item.CorrectStreak = 0;
                item.IntervalDays = ReviewIntervals[0];
                item.DueAt = now.AddDays(item.IntervalDays);
                item.IsMastered = false;
                item.UpdatedAt = now;
            }
            else if (item is { IsMastered: false })
            {
                // Only a review that was due counts as progress; answering early keeps the schedule.
                if (item.DueAt <= now.AddHours(1))
                {
                    item.CorrectStreak++;
                    if (item.CorrectStreak >= ReviewIntervals.Length)
                    {
                        item.IsMastered = true;
                    }
                    else
                    {
                        item.IntervalDays = ReviewIntervals[item.CorrectStreak];
                        item.DueAt = now.AddDays(item.IntervalDays);
                    }
                    item.UpdatedAt = now;
                }
            }
        }
    }

    public async Task<LearnerTopicProgress?> RecalculateTopicAsync(string learnerId, int topicId, CancellationToken ct = default)
    {
        var activities = await db.LearningActivities.AsNoTracking()
            .Where(a => a.LearnerId == learnerId && a.TopicId == topicId)
            .OrderBy(a => a.OccurredAt).ThenBy(a => a.LearningActivityId)
            .Select(a => new { a.QuestionId, a.IsCorrect, a.Score, a.MaxScore, a.OccurredAt })
            .ToListAsync(ct);

        var progress = await db.LearnerTopicProgress
            .FirstOrDefaultAsync(p => p.LearnerId == learnerId && p.TopicId == topicId, ct);

        if (activities.Count == 0)
        {
            if (progress is not null)
            {
                db.LearnerTopicProgress.Remove(progress);
                await db.SaveChangesAsync(ct);
            }
            return null;
        }

        var answers = activities.Where(a => a.QuestionId != null && a.IsCorrect != null).ToList();
        var practicals = activities.Where(a => a.Score != null && a.MaxScore > 0).ToList();
        var recent = answers.TakeLast(Math.Max(1, _opt.RecentWindow)).ToList();

        var stats = ProgressMath.Compute(
            answers.Count, answers.Count(a => a.IsCorrect == true),
            recent.Count, recent.Count(a => a.IsCorrect == true), _opt);

        if (progress is null)
        {
            progress = new LearnerTopicProgress { LearnerId = learnerId, TopicId = topicId };
            db.LearnerTopicProgress.Add(progress);
        }

        var wasCompleted = progress.IsCompleted;
        progress.AnsweredCount = answers.Count;
        progress.CorrectCount = answers.Count(a => a.IsCorrect == true);
        progress.Accuracy = stats.Accuracy;
        progress.RecentAccuracy = stats.RecentAccuracy;
        progress.PracticalCount = practicals.Count;
        progress.PracticalAverage = practicals.Count == 0
            ? null
            : Math.Round(practicals.Average(p => (double)(p.Score!.Value / p.MaxScore!.Value) * 100), 1);
        progress.IsCompleted = stats.IsCompleted;
        progress.CompletedAt = stats.IsCompleted ? (wasCompleted ? progress.CompletedAt : DateTime.UtcNow) : null;
        progress.LastActivityAt = activities[^1].OccurredAt;
        progress.UpdatedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Two requests created the same (learner, topic) row at the same time: the unique index stopped the
            // duplicate. The other request already stored an equivalent row, so this is safe to ignore.
            logger.LogWarning(ex, "Concurrent progress update for learner {LearnerId}, topic {TopicId}", learnerId, topicId);
            db.ChangeTracker.Clear();
        }
        return progress;
    }

    // ------------------------------------------------------------------ queries

    public async Task<LearnerDashboardViewModel> GetDashboardAsync(string learnerId, CancellationToken ct = default)
    {
        var mastery = await GetTopicRowsAsync(learnerId, ct);
        var now = DateTime.UtcNow;
        var since30 = now.Date.AddDays(-29);

        var answers = db.LearningActivities.AsNoTracking().Where(a => a.LearnerId == learnerId && a.QuestionId != null);
        var answerStats = new
        {
            Total = await answers.CountAsync(ct),
            Correct = await answers.CountAsync(a => a.IsCorrect == true, ct)
        };

        var offset = TimeZoneInfo.Local.GetUtcOffset(now).TotalMinutes;
        var activeDays = await db.LearningActivities.AsNoTracking()
            .Where(a => a.LearnerId == learnerId && a.OccurredAt >= now.Date.AddDays(-400))
            .Select(a => a.OccurredAt.AddMinutes(offset).Date) // days of the learner's clock, not UTC days
            .Distinct()
            .ToListAsync(ct);

        var last14Raw = await db.LearningActivities.AsNoTracking()
            .Where(a => a.LearnerId == learnerId && a.QuestionId != null && a.OccurredAt >= now.Date.AddDays(-13))
            .GroupBy(a => a.OccurredAt.Date)
            .Select(g => new { Day = g.Key, Answers = g.Count(), Correct = g.Count(a => a.IsCorrect == true) })
            .ToListAsync(ct);

        var practicalStats = await db.LearningActivities.AsNoTracking()
            .Where(a => a.LearnerId == learnerId && a.Source == LearningActivitySource.Practical)
            .Select(a => new { a.Score, a.MaxScore })
            .ToListAsync(ct);

        var fullName = await db.Users.Where(u => u.Id == learnerId).Select(u => u.FullName).FirstOrDefaultAsync(ct);

        var recommendations = await adaptive.GetRecommendationsAsync(learnerId, 0, ct);

        return new LearnerDashboardViewModel
        {
            FullName = fullName ?? string.Empty,
            TotalTopics = mastery.Count,
            CompletedTopics = mastery.Count(t => t.IsCompleted),
            StartedTopics = mastery.Count(t => t.Status != TopicStatus.NotStarted),
            QuestionsAnswered = answerStats.Total,
            OverallAccuracy = answerStats is { Total: > 0 } ? Math.Round(answerStats.Correct * 100.0 / answerStats.Total, 1) : 0,
            StudyStreakDays = ProgressMath.StreakDays(activeDays.Select(DateOnly.FromDateTime), DateOnly.FromDateTime(now.AddMinutes(offset))),
            ActiveDaysLast30 = activeDays.Count(d => d >= since30),
            DueReviews = recommendations.DueReviews.Count,
            PracticalGraded = practicalStats.Count,
            PracticalAverage = practicalStats.Count == 0 ? null
                : Math.Round(practicalStats.Average(p => (double)(p.Score!.Value / p.MaxScore!.Value) * 100), 1),
            Topics = mastery
                .Where(t => t.Status != TopicStatus.NotStarted)
                .OrderByDescending(t => t.LastActivityAt)
                .Take(8)
                .ToList(),
            RecentActivity = (await QueryActivity(learnerId, new ActivityFilter()).Take(8).ToListAsync(ct)),
            RecentPracticals = (await QueryActivity(learnerId, new ActivityFilter { Source = LearningActivitySource.Practical })
                .Take(5).ToListAsync(ct)),
            Last14Days = Enumerable.Range(0, 14)
                .Select(i => now.Date.AddDays(i - 13))
                .Select(d => new DailyActivityPoint
                {
                    Day = DateOnly.FromDateTime(d),
                    Answers = last14Raw.FirstOrDefault(x => x.Day == d)?.Answers ?? 0,
                    Correct = last14Raw.FirstOrDefault(x => x.Day == d)?.Correct ?? 0
                })
                .ToList(),
            WeakTopics = recommendations.Topics.Take(3).ToList()
        };
    }

    private const int TopicPageSize = 20;

    public async Task<TopicMasteryViewModel> GetTopicMasteryAsync(string learnerId, TopicFilter? filter = null, CancellationToken ct = default)
    {
        filter ??= new TopicFilter();
        var all = await GetTopicRowsAsync(learnerId, ct);
        var search = filter.Search?.Trim();
        var rows = all.Where(r => (filter.ModuleId is null || r.ModuleId == filter.ModuleId)
            && (filter.Status is null || r.Status == filter.Status)
            && (string.IsNullOrEmpty(search) || r.TopicName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || r.ModuleName.Contains(search, StringComparison.CurrentCultureIgnoreCase))).ToList();
        var pages = Math.Max(1, (rows.Count + TopicPageSize - 1) / TopicPageSize);
        var page = Math.Clamp(filter.Page, 1, pages);
        var shown = rows.Skip((page - 1) * TopicPageSize).Take(TopicPageSize).ToList();
        return new TopicMasteryViewModel
        {
            Filter = filter,
            Items = new PaginatedList<TopicProgressRow>(shown, rows.Count, page, TopicPageSize),
            ModuleOptions = all.Select(r => (r.ModuleId, r.ModuleName)).Distinct().ToList(),
            Modules = shown.GroupBy(r => new { r.ModuleId, r.ModuleName })
                .Select(g => new ModuleMasteryGroup
                {
                    ModuleName = g.Key.ModuleName, Topics = g.ToList(),
                    CompletedTopics = all.Count(t => t.ModuleId == g.Key.ModuleId && t.IsCompleted),
                    TotalTopics = all.Count(t => t.ModuleId == g.Key.ModuleId)
                })
                .ToList(),
            CompletionAccuracy = _opt.CompletionAccuracy,
            MinAnswersForCompletion = _opt.MinAnswersForCompletion,
            WeakAccuracy = _opt.WeakAccuracy
        };
    }

    /// <summary>Every active topic (in active modules), joined with the learner's progress row when there is one.</summary>
    internal async Task<List<TopicProgressRow>> GetTopicRowsAsync(string learnerId, CancellationToken ct)
    {
        var topics = await db.Topics.AsNoTracking()
            .Where(t => t.IsActive && t.Module != null && t.Module.IsActive)
            .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Select(t => new { t.TopicId, t.Name, t.ModuleId, ModuleName = t.Module!.Name })
            .ToListAsync(ct);

        var progress = await db.LearnerTopicProgress.AsNoTracking()
            .Where(p => p.LearnerId == learnerId)
            .ToDictionaryAsync(p => p.TopicId, ct);

        return topics.Select(t =>
        {
            progress.TryGetValue(t.TopicId, out var p);
            var row = new TopicProgressRow
            {
                TopicId = t.TopicId,
                TopicName = t.Name,
                ModuleId = t.ModuleId,
                ModuleName = t.ModuleName,
                AnsweredCount = p?.AnsweredCount ?? 0,
                CorrectCount = p?.CorrectCount ?? 0,
                Accuracy = p?.Accuracy ?? 0,
                RecentAccuracy = p?.RecentAccuracy ?? 0,
                PracticalCount = p?.PracticalCount ?? 0,
                PracticalAverage = p?.PracticalAverage,
                IsCompleted = p?.IsCompleted ?? false,
                CompletedAt = p?.CompletedAt,
                LastActivityAt = p?.LastActivityAt
            };
            row.Status = ProgressMath.Status(row.AnsweredCount + row.PracticalCount, row.AnsweredCount,
                row.RecentAccuracy, row.IsCompleted, _opt);
            row.CompletionPercent = ProgressMath.CompletionPercent(row.AnsweredCount, row.Accuracy, row.IsCompleted, _opt);
            return row;
        }).ToList();
    }

    public Task<PaginatedList<ActivityRowViewModel>> GetActivityAsync(string learnerId, ActivityFilter filter,
        int pageSize = 15, CancellationToken ct = default) =>
        PaginatedList<ActivityRowViewModel>.CreateAsync(QueryActivity(learnerId, filter), Math.Max(1, filter.Page), pageSize);

    private IQueryable<ActivityRowViewModel> QueryActivity(string learnerId, ActivityFilter filter)
    {
        var q = db.LearningActivities.AsNoTracking().Where(a => a.LearnerId == learnerId);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            q = q.Where(a => a.Topic!.Name.Contains(s) || a.Topic.Module!.Name.Contains(s) || (a.Question != null && a.Question.Content.Contains(s)));
        }
        if (filter.Source is { } source) q = q.Where(a => a.Source == source);
        if (filter.TopicId is { } topicId) q = q.Where(a => a.TopicId == topicId);
        if (filter.Correct is { } correct) q = q.Where(a => a.IsCorrect == correct);
        if (filter.From is { } from) q = q.Where(a => a.OccurredAt >= from.Date);
        if (filter.To is { } to) q = q.Where(a => a.OccurredAt < to.Date.AddDays(1));

        return q.OrderByDescending(a => a.OccurredAt).ThenByDescending(a => a.LearningActivityId)
            .Select(a => new ActivityRowViewModel
            {
                OccurredAt = a.OccurredAt,
                Source = a.Source,
                TopicName = a.Topic!.Name,
                ModuleName = a.Topic.Module!.Name,
                QuestionId = a.QuestionId,
                QuestionText = a.Question != null ? a.Question.Content : null,
                IsCorrect = a.IsCorrect,
                Score = a.Score,
                MaxScore = a.MaxScore,
                DurationSeconds = a.DurationSeconds
            });
    }

    public Task<bool> HasAnsweredAsync(string learnerId, int questionId, CancellationToken ct = default) =>
        db.LearningActivities.AnyAsync(a => a.LearnerId == learnerId && a.QuestionId == questionId, ct);
}

/// <summary>Pure calculation rules, kept separate so they are easy to unit test and to explain in the report.</summary>
public static class ProgressMath
{
    public record TopicStats(double Accuracy, double RecentAccuracy, bool IsCompleted);

    public static TopicStats Compute(int answered, int correct, int recentAnswered, int recentCorrect, ProgressOptions opt)
    {
        var accuracy = answered == 0 ? 0 : Math.Round(correct * 100.0 / answered, 1);
        var recent = recentAnswered == 0 ? 0 : Math.Round(recentCorrect * 100.0 / recentAnswered, 1);
        var completed = answered >= opt.MinAnswersForCompletion && accuracy >= opt.CompletionAccuracy;
        return new TopicStats(accuracy, recent, completed);
    }

    public static TopicStatus Status(int activityCount, int answered, double recentAccuracy, bool completed, ProgressOptions opt)
    {
        if (activityCount == 0) return TopicStatus.NotStarted;
        if (completed) return TopicStatus.Completed;
        if (answered >= opt.MinAnswersForWeakness && recentAccuracy < opt.WeakAccuracy) return TopicStatus.Weak;
        return TopicStatus.InProgress;
    }

    /// <summary>Progress bar value: half for answering enough questions, half for reaching the accuracy target.</summary>
    public static double CompletionPercent(int answered, double accuracy, bool completed, ProgressOptions opt)
    {
        if (completed) return 100;
        var volume = opt.MinAnswersForCompletion <= 0 ? 1 : Math.Min(1, answered / (double)opt.MinAnswersForCompletion);
        var quality = opt.CompletionAccuracy <= 0 ? 1 : Math.Min(1, accuracy / opt.CompletionAccuracy);
        return Math.Round((volume * 0.5 + quality * 0.5) * 100 * (answered > 0 ? 1 : 0), 0);
    }

    /// <summary>Consecutive days with activity, ending today (or yesterday, so the streak survives until the day is over).</summary>
    public static int StreakDays(IEnumerable<DateOnly> activeDays, DateOnly today)
    {
        var set = activeDays.ToHashSet();
        var day = set.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (set.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }
}
