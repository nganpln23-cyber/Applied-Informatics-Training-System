using System.Text.Json;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.StudyGames;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>
/// Quick quiz ("thi nhanh"): 10 random single-choice questions of a topic, 12 seconds per question, graded on the
/// server. Score = 100 per correct answer + time bonus, so faster and more accurate learners rank higher.
/// </summary>
public class QuickQuizService(ApplicationDbContext db, IClassAccessService classAccess, IProgressService progress) : IQuickQuizService
{
    public const int LeaderboardSize = 10;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Published single-choice questions with exactly one correct option.</summary>
    public static IQueryable<Question> Quizzable(ApplicationDbContext db) =>
        db.Questions.AsNoTracking().Where(q => q.IsPublished && q.QuestionType == QuestionType.SingleChoice
                                               && q.Topic!.IsActive && q.Topic.Module!.IsActive
                                               && q.AnswerOptions.Count >= 2 && q.AnswerOptions.Count(o => o.IsCorrect) == 1);

    /// <summary>Time bonus: up to 2 points per second left, scaled by the share of correct answers.</summary>
    public static int TimeBonus(int correct, int total, int durationSeconds, int limitSeconds) =>
        total == 0 || correct == 0 ? 0 : (int)Math.Floor(Math.Max(0, limitSeconds - durationSeconds) * 2.0 * correct / total);

    public static int ScoreOf(int correct, int total, int durationSeconds, int limitSeconds) =>
        correct * 100 + TimeBonus(correct, total, durationSeconds, limitSeconds);

    private IQueryable<int> WritableModuleIds(string learnerId)
    {
        var writable = classAccess.WritableClassIds(learnerId);
        return db.Classes.Where(c => writable.Contains(c.ClassId)).Select(c => c.ModuleId);
    }

    private static bool Expired(QuickQuizRun run, DateTime now) =>
        now > run.StartedAt.AddSeconds(run.TimeLimitSeconds + IQuickQuizService.GraceSeconds);

    public async Task<(OperationResult Result, int RunId)> StartAsync(int topicId, string learnerId, CancellationToken ct = default)
    {
        var modules = WritableModuleIds(learnerId);
        if (!await db.Topics.AnyAsync(t => t.TopicId == topicId && t.IsActive && t.Module!.IsActive && modules.Contains(t.ModuleId), ct))
            return (OperationResult.Fail("Chủ đề này không thuộc lớp đang mở của bạn."), 0);

        var now = DateTime.UtcNow;
        var open = await db.QuickQuizRuns.Where(r => r.LearnerId == learnerId && r.TopicId == topicId && r.SubmittedAt == null)
            .OrderByDescending(r => r.StartedAt).FirstOrDefaultAsync(ct);
        if (open != null && !Expired(open, now)) return (OperationResult.Ok(), open.Id);

        var ids = await Quizzable(db).Where(q => q.TopicId == topicId)
            .OrderBy(q => Guid.NewGuid()).Take(IQuickQuizService.QuestionCount).Select(q => q.QuestionId).ToListAsync(ct);
        if (ids.Count < IQuickQuizService.MinQuestions)
            return (OperationResult.Fail($"Chủ đề cần ít nhất {IQuickQuizService.MinQuestions} câu hỏi một đáp án đã công bố để thi nhanh."), 0);

        var run = new QuickQuizRun
        {
            TopicId = topicId, LearnerId = learnerId, QuestionIds = string.Join(',', ids), StartedAt = now,
            TimeLimitSeconds = ids.Count * IQuickQuizService.SecondsPerQuestion, Total = ids.Count
        };
        db.QuickQuizRuns.Add(run);
        await db.SaveChangesAsync(ct);
        return (OperationResult.Ok(), run.Id);
    }

    private static List<int> IdsOf(QuickQuizRun run) =>
        run.QuestionIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

    public async Task<QuickQuizPlayViewModel?> GetPlayAsync(int runId, string learnerId, CancellationToken ct = default)
    {
        var run = await db.QuickQuizRuns.AsNoTracking().Include(r => r.Topic!).ThenInclude(t => t.Module)
            .FirstOrDefaultAsync(r => r.Id == runId && r.LearnerId == learnerId, ct);
        var now = DateTime.UtcNow;
        if (run is null || run.SubmittedAt != null || Expired(run, now)) return null;

        var ids = IdsOf(run);
        // Options are sent without IsCorrect and in random order.
        var questions = await db.Questions.AsNoTracking().Where(q => ids.Contains(q.QuestionId))
            .Select(q => new { q.QuestionId, q.Content, q.ImagePath, Options = q.AnswerOptions.Select(o => new QuizOption(o.OptionId, o.Content)).ToList() })
            .ToListAsync(ct);
        var byId = questions.ToDictionary(q => q.QuestionId);

        var remaining = (int)Math.Ceiling((run.StartedAt.AddSeconds(run.TimeLimitSeconds) - now).TotalSeconds);
        return new QuickQuizPlayViewModel
        {
            RunId = run.Id, TopicId = run.TopicId, TopicName = run.Topic?.Name ?? string.Empty, ModuleName = run.Topic?.Module?.Name ?? string.Empty,
            TimeLimitSeconds = run.TimeLimitSeconds, RemainingSeconds = Math.Max(0, remaining),
            Questions = ids.Where(byId.ContainsKey).Select((id, i) =>
            {
                var q = byId[id];
                return new QuizQuestion(id, i + 1, q.Content, q.ImagePath, StudyGameRules.Shuffle(q.Options));
            }).ToList()
        };
    }

    public async Task<bool> SubmitAsync(int runId, IReadOnlyDictionary<int, int> answers, string learnerId, CancellationToken ct = default)
    {
        var run = await db.QuickQuizRuns.FirstOrDefaultAsync(r => r.Id == runId && r.LearnerId == learnerId, ct);
        if (run is null) return false;
        if (run.SubmittedAt != null) return true; // double submit: keep the first result

        var now = DateTime.UtcNow;
        var ids = IdsOf(run);
        var late = Expired(run, now);
        // A late submission (time limit + grace passed) scores nothing: the page submits by itself when time is up.
        var given = late ? new Dictionary<int, int>() : answers.Where(a => ids.Contains(a.Key)).ToDictionary(a => a.Key, a => a.Value);

        var correctOptions = await db.AnswerOptions.AsNoTracking()
            .Where(o => ids.Contains(o.QuestionId) && o.IsCorrect)
            .Select(o => new { o.QuestionId, o.OptionId }).ToListAsync(ct);
        var correctById = correctOptions.GroupBy(o => o.QuestionId).ToDictionary(g => g.Key, g => g.First().OptionId);

        var results = given.Select(a => new QuestionResultInput(a.Key, correctById.TryGetValue(a.Key, out var c) && c == a.Value)).ToList();
        run.Correct = results.Count(r => r.IsCorrect);
        run.Total = ids.Count;
        run.DurationSeconds = Math.Min(run.TimeLimitSeconds, (int)Math.Ceiling((now - run.StartedAt).TotalSeconds));
        run.Score = late ? 0 : ScoreOf(run.Correct, run.Total, run.DurationSeconds, run.TimeLimitSeconds);
        run.AnswersJson = JsonSerializer.Serialize(given, Json);
        run.SubmittedAt = now;
        await db.SaveChangesAsync(ct);

        if (results.Count > 0)
            await progress.RecordQuestionResultsAsync(learnerId, LearningActivitySource.Practice, results, null, ct);
        return true;
    }

    public async Task<QuickQuizResultViewModel?> GetResultAsync(int runId, string learnerId, CancellationToken ct = default)
    {
        var run = await db.QuickQuizRuns.AsNoTracking().Include(r => r.Topic)
            .FirstOrDefaultAsync(r => r.Id == runId && r.LearnerId == learnerId && r.SubmittedAt != null, ct);
        if (run is null) return null;

        var ids = IdsOf(run);
        var given = string.IsNullOrEmpty(run.AnswersJson) ? [] : JsonSerializer.Deserialize<Dictionary<int, int>>(run.AnswersJson, Json) ?? [];
        var questions = await db.Questions.AsNoTracking().Where(q => ids.Contains(q.QuestionId))
            .Select(q => new { q.QuestionId, q.Content, q.Explanation, Options = q.AnswerOptions.Select(o => new { o.OptionId, o.Content, o.IsCorrect }).ToList() })
            .ToDictionaryAsync(q => q.QuestionId, ct);

        var lines = ids.Where(questions.ContainsKey).Select((id, i) =>
        {
            var q = questions[id];
            var chosen = given.TryGetValue(id, out var o) ? q.Options.FirstOrDefault(x => x.OptionId == o) : null;
            var right = q.Options.FirstOrDefault(x => x.IsCorrect);
            return new QuizResultLine(i + 1, q.Content, chosen?.Content, right?.Content ?? string.Empty, chosen?.IsCorrect == true, q.Explanation);
        }).ToList();

        var best = await db.QuickQuizRuns.Where(r => r.LearnerId == learnerId && r.TopicId == run.TopicId && r.SubmittedAt != null && r.Id != run.Id)
            .MaxAsync(r => (int?)r.Score, ct);
        var late = run.SubmittedAt > run.StartedAt.AddSeconds(run.TimeLimitSeconds + IQuickQuizService.GraceSeconds);

        return new QuickQuizResultViewModel
        {
            RunId = run.Id, TopicId = run.TopicId, TopicName = run.Topic?.Name ?? string.Empty,
            Correct = run.Correct, Total = run.Total, Score = run.Score, DurationSeconds = run.DurationSeconds,
            TimeLimitSeconds = run.TimeLimitSeconds, TimeBonus = run.Score - run.Correct * 100, Late = late,
            IsPersonalBest = run.Score > 0 && (best is null || run.Score > best), Lines = lines,
            Leaderboard = await GetLeaderboardAsync(run.TopicId, learnerId, ct) ?? new LeaderboardViewModel()
        };
    }

    // ------------------------------------------------------------------ leaderboards

    /// <summary>Best submitted run of each learner, ranked: higher score, then less time, then earlier.</summary>
    private async Task<List<LeaderboardRow>> RankAsync(int topicId, IQueryable<string> learnerIds, string? viewerId, CancellationToken ct)
    {
        var runs = await db.QuickQuizRuns.AsNoTracking()
            .Where(r => r.TopicId == topicId && r.SubmittedAt != null && learnerIds.Contains(r.LearnerId))
            .Select(r => new { r.LearnerId, Name = r.Learner!.FullName, r.Score, r.Correct, r.Total, r.DurationSeconds, At = r.SubmittedAt!.Value })
            .ToListAsync(ct);

        var best = runs.GroupBy(r => r.LearnerId)
            .Select(g => g.OrderByDescending(r => r.Score).ThenBy(r => r.DurationSeconds).ThenBy(r => r.At).First())
            .OrderByDescending(r => r.Score).ThenBy(r => r.DurationSeconds).ThenBy(r => r.At)
            .ToList();

        var rows = new List<LeaderboardRow>();
        for (var i = 0; i < best.Count; i++)
        {
            var r = best[i];
            // Same score and same time share a rank (1, 2, 2, 4).
            var rank = i > 0 && best[i - 1].Score == r.Score && best[i - 1].DurationSeconds == r.DurationSeconds ? rows[i - 1].Rank : i + 1;
            rows.Add(new LeaderboardRow(rank, r.LearnerId, r.Name, r.Score, r.Correct, r.Total, r.DurationSeconds, r.At, r.LearnerId == viewerId));
        }
        return rows;
    }

    public async Task<LeaderboardViewModel?> GetLeaderboardAsync(int topicId, string learnerId, CancellationToken ct = default)
    {
        var topic = await db.Topics.AsNoTracking().Where(t => t.TopicId == topicId && t.IsActive)
            .Select(t => new { t.TopicId, t.Name, t.ModuleId, ModuleName = t.Module!.Name }).FirstOrDefaultAsync(ct);
        if (topic is null) return null;

        // Classmates: learners of the viewer's classes (locked ones too, read only) that teach this topic's module.
        var enrolled = classAccess.EnrolledClassIds(learnerId);
        var classIds = db.Classes.Where(c => enrolled.Contains(c.ClassId) && c.ModuleId == topic.ModuleId).Select(c => c.ClassId);
        var classNames = await db.Classes.AsNoTracking().Where(c => classIds.Contains(c.ClassId)).Select(c => c.Code).ToListAsync(ct);
        if (classNames.Count == 0) return null;
        var learners = db.ClassEnrollments.Where(e => classIds.Contains(e.ClassId) && !e.IsDeleted).Select(e => e.LearnerId);

        var rows = await RankAsync(topicId, learners, learnerId, ct);
        var modules = WritableModuleIds(learnerId);
        var canPlay = await db.Topics.AnyAsync(t => t.TopicId == topicId && t.Module!.IsActive && modules.Contains(t.ModuleId), ct)
                      && await Quizzable(db).CountAsync(q => q.TopicId == topicId, ct) >= IQuickQuizService.MinQuestions;

        return new LeaderboardViewModel
        {
            TopicId = topic.TopicId, TopicName = topic.Name, ModuleName = topic.ModuleName,
            Scope = "Lớp " + string.Join(", ", classNames), Rows = rows.Take(LeaderboardSize).ToList(),
            Me = rows.Skip(LeaderboardSize).FirstOrDefault(r => r.IsMe), Participants = rows.Count, CanPlay = canPlay
        };
    }

    public async Task<StaffLeaderboardViewModel> GetStaffLeaderboardAsync(int? classId, int? topicId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var classes = db.Classes.AsNoTracking();
        if (!isAdmin)
        {
            var mine = classAccess.InstructorClassIds(userId);
            classes = classes.Where(c => mine.Contains(c.ClassId));
        }
        var classList = await classes.OrderByDescending(c => c.StartDate).ThenBy(c => c.Code)
            .Select(c => new { c.ClassId, c.ModuleId, Name = c.Code + " – " + c.Name }).ToListAsync(ct);

        var selected = classList.FirstOrDefault(c => c.ClassId == classId) ?? classList.FirstOrDefault();
        var topics = selected == null ? [] : await db.Topics.AsNoTracking()
            .Where(t => t.ModuleId == selected.ModuleId && t.IsActive)
            .OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name).Select(t => new { t.TopicId, t.Name }).ToListAsync(ct);
        var topic = topics.FirstOrDefault(t => t.TopicId == topicId) ?? topics.FirstOrDefault();

        LeaderboardViewModel? board = null;
        if (selected != null && topic != null)
        {
            var learners = db.ClassEnrollments.Where(e => e.ClassId == selected.ClassId && !e.IsDeleted).Select(e => e.LearnerId);
            // Staff see the whole class, not just the top 10.
            var rows = await RankAsync(topic.TopicId, learners, null, ct);
            board = new LeaderboardViewModel
            {
                TopicId = topic.TopicId, TopicName = topic.Name, Scope = selected.Name, Rows = rows, Participants = rows.Count
            };
        }

        return new StaffLeaderboardViewModel
        {
            ClassId = selected?.ClassId, TopicId = topic?.TopicId,
            Classes = new SelectList(classList, "ClassId", "Name", selected?.ClassId),
            Topics = new SelectList(topics, "TopicId", "Name", topic?.TopicId),
            Board = board
        };
    }
}
