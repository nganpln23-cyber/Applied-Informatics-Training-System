using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Study;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class StudyPlanService(ApplicationDbContext db, IAdaptivePracticeService adaptive, IPracticalAccessService practical,
    TimeProvider clock) : IStudyPlanService
{
    public const int MaxDays = 120, QuestionsPerTopic = 10, MaxTopicsPerDay = 3;

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
    private double Offset => clock.GetLocalNow().Offset.TotalMinutes;

    public async Task<StudyPlanViewModel> GetAsync(string learnerId, CancellationToken ct = default)
    {
        var modules = await db.Modules.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name)
            .Select(m => new SelectListItem(m.Name, m.ModuleId.ToString())).ToListAsync(ct);
        var plan = await db.StudyPlans.AsNoTracking().FirstOrDefaultAsync(p => p.LearnerId == learnerId, ct);
        var form = new StudyPlanFormViewModel { Modules = modules };
        if (plan is null) return new StudyPlanViewModel { Form = form, Today = Today };
        return new StudyPlanViewModel
        {
            Form = form, HasPlan = true, Goal = plan.Goal, TargetDate = plan.TargetDate, Today = Today,
            Items = await GetItemsAsync(plan, ct)
        };
    }

    /// <summary>An item is done when the learner ticked it, or did that work on that day.</summary>
    private async Task<List<StudyPlanItemViewModel>> GetItemsAsync(StudyPlan plan, CancellationToken ct)
    {
        var items = await db.StudyPlanItems.AsNoTracking().Where(i => i.StudyPlanId == plan.StudyPlanId)
            .OrderBy(i => i.Day).ThenBy(i => i.StudyPlanItemId)
            .Select(i => new { i.StudyPlanItemId, i.Day, i.Kind, i.TopicId, Topic = i.Topic!.Name, Module = i.Topic.Module!.Name, i.QuestionTarget, i.DoneAt })
            .ToListAsync(ct);
        var offset = Offset;
        var since = plan.CreatedAt.AddDays(-1);
        var answers = (await db.LearningActivities.AsNoTracking()
                .Where(a => a.LearnerId == plan.LearnerId && a.QuestionId != null && a.OccurredAt >= since)
                .GroupBy(a => new { a.OccurredAt.AddMinutes(offset).Date, a.TopicId })
                .Select(g => new { g.Key.Date, g.Key.TopicId, Count = g.Count() }).ToListAsync(ct))
            .Select(a => (Day: DateOnly.FromDateTime(a.Date), a.TopicId, a.Count)).ToList();
        var examDays = (await db.ExamAttempts.AsNoTracking()
                .Where(a => a.LearnerId == plan.LearnerId && a.SubmittedAt != null && a.SubmittedAt >= since)
                .Select(a => a.SubmittedAt!.Value).ToListAsync(ct))
            .Select(d => DateOnly.FromDateTime(d.AddMinutes(offset))).ToHashSet();

        return items.Select(i =>
        {
            var worked = i.Kind switch
            {
                StudyPlanItemKind.Topic => answers.Where(a => a.Day == i.Day && a.TopicId == i.TopicId).Sum(a => a.Count) >= i.QuestionTarget,
                StudyPlanItemKind.Review => answers.Where(a => a.Day == i.Day).Sum(a => a.Count) >= i.QuestionTarget,
                _ => examDays.Contains(i.Day)
            };
            var (title, detail, href) = i.Kind switch
            {
                StudyPlanItemKind.Topic => (i.Topic ?? "", $"{i.Module} · {i.QuestionTarget} câu luyện tập", $"/Practice?topicId={i.TopicId}"),
                StudyPlanItemKind.Review => ("Ôn lại câu làm sai", $"{i.QuestionTarget} câu theo lịch ôn", "/Progress/Recommended"),
                _ => ("Làm một đề thi thử", "Tính giờ như thi thật", "/Examination")
            };
            return new StudyPlanItemViewModel(i.StudyPlanItemId, i.Day, i.Kind, i.TopicId, title, detail, href, i.DoneAt != null || worked, worked);
        }).ToList();
    }

    public async Task<(OperationResult Result, int LeftOut)> CreateAsync(StudyPlanFormViewModel form, string learnerId, CancellationToken ct = default)
    {
        var today = Today;
        var days = form.TargetDate is { } target ? target.DayNumber - today.DayNumber : 0;
        if (days < 1 || days > MaxDays)
            return (OperationResult.Fail(nameof(form.TargetDate), $"Ngày thi phải từ ngày mai đến {MaxDays} ngày nữa."), 0);

        // Weak topics first, then started ones, then new ones. Finished topics are left out.
        var topics = (await adaptive.GetRecommendationsAsync(learnerId, 0, ct)).Topics.Select(t => t.TopicId).ToList();
        if (form.ModuleId is { } moduleId)
        {
            var inModule = await db.Topics.Where(t => t.ModuleId == moduleId).Select(t => t.TopicId).ToListAsync(ct);
            topics = topics.Where(inModule.Contains).ToList();
        }

        var items = Build(today, days, topics);
        var old = await db.StudyPlans.Include(p => p.Items).FirstOrDefaultAsync(p => p.LearnerId == learnerId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (old is not null)
        {
            db.StudyPlans.Remove(old);
            await db.SaveChangesAsync(ct);
        }
        db.StudyPlans.Add(new StudyPlan
        {
            LearnerId = learnerId, Goal = form.Goal.Trim(), TargetDate = form.TargetDate!.Value,
            CreatedAt = clock.GetUtcNow().UtcDateTime, Items = items
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (OperationResult.Ok(), topics.Count - items.Where(i => i.TopicId != null).Select(i => i.TopicId).Distinct().Count());
    }

    /// <summary>Every 7th day is review + mock exam, the last day before the exam is a mock exam, the other days are topics.</summary>
    internal static List<StudyPlanItem> Build(DateOnly today, int days, IReadOnlyList<int> topics)
    {
        bool IsExamDay(int d) => d == days - 1 || (d + 1) % 7 == 0;
        var topicDays = Enumerable.Range(0, days).Where(d => !IsExamDay(d) || days == 1).ToList();
        var perDay = Math.Clamp((int)Math.Ceiling(topics.Count / (double)Math.Max(1, topicDays.Count)), 1, MaxTopicsPerDay);
        var items = new List<StudyPlanItem>();
        var next = 0;
        for (var d = 0; d < days; d++)
        {
            var day = today.AddDays(d);
            if (topicDays.Contains(d))
            {
                // When every topic has had its day, start again from the weakest one.
                foreach (var _ in Enumerable.Range(0, Math.Min(perDay, topics.Count)))
                    items.Add(new StudyPlanItem { Day = day, Kind = StudyPlanItemKind.Topic, TopicId = topics[next++ % topics.Count], QuestionTarget = QuestionsPerTopic });
            }
            if (IsExamDay(d) || topics.Count == 0)
                items.Add(new StudyPlanItem { Day = day, Kind = StudyPlanItemKind.Review, QuestionTarget = QuestionsPerTopic });
            if (IsExamDay(d))
                items.Add(new StudyPlanItem { Day = day, Kind = StudyPlanItemKind.MockExam });
        }
        return items;
    }

    public async Task<bool> ToggleAsync(int itemId, string learnerId, CancellationToken ct = default)
    {
        var item = await db.StudyPlanItems.FirstOrDefaultAsync(i => i.StudyPlanItemId == itemId && i.StudyPlan!.LearnerId == learnerId, ct);
        if (item is null) return false;
        item.DoneAt = item.DoneAt is null ? clock.GetUtcNow().UtcDateTime : null;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteAsync(string learnerId, CancellationToken ct = default)
    {
        var plan = await db.StudyPlans.Include(p => p.Items).FirstOrDefaultAsync(p => p.LearnerId == learnerId, ct);
        if (plan is null) return;
        db.StudyPlans.Remove(plan);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ReminderViewModel>> GetRemindersAsync(string learnerId, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var today = Today;
        var list = new List<ReminderViewModel>();

        foreach (var a in (await practical.GetLearnerAssignmentsAsync(learnerId, ct)).Where(a => a.IsOpen && !a.IsPastDue && !a.IsReadOnly && a.DueAt < now.AddHours(48)))
        {
            var open = a.Exercises.Count(e => e.Status is null);
            if (open > 0)
                list.Add(new("file", $"{a.SetTitle}: còn {open} bài chưa nộp, hạn {a.DueAt!.Value.AddMinutes(Offset):HH:mm dd/MM}", "/PracticalTask", true));
        }

        var plan = await db.StudyPlans.AsNoTracking().FirstOrDefaultAsync(p => p.LearnerId == learnerId, ct);
        if (plan is not null && plan.TargetDate >= today)
        {
            var items = await GetItemsAsync(plan, ct);
            var todo = items.Where(i => i.Day == today && !i.IsDone).ToList();
            var overdue = items.Count(i => i.Day < today && !i.IsDone);
            var left = plan.TargetDate.DayNumber - today.DayNumber;
            if (left <= 7) list.Add(new("calendar", left == 0 ? $"Hôm nay là ngày thi: {plan.Goal}" : $"Còn {left} ngày đến kỳ thi: {plan.Goal}", "/StudyPlan", left <= 1));
            if (todo.Count > 0) list.Add(new("target", "Kế hoạch hôm nay: " + string.Join(", ", todo.Select(i => i.Title)), "/StudyPlan"));
            if (overdue > 0) list.Add(new("clock", $"{overdue} mục trong kế hoạch đã quá ngày", "/StudyPlan", true));
        }

        var due = await db.ReviewItems.CountAsync(r => r.LearnerId == learnerId && !r.IsMastered && r.DueAt <= now && r.Question!.IsPublished, ct);
        if (due > 0) list.Add(new("history", $"{due} câu làm sai đã đến lịch ôn lại", "/Progress/Recommended"));

        var offset = Offset;
        var days = (await db.LearningActivities.AsNoTracking().Where(a => a.LearnerId == learnerId && a.OccurredAt >= now.AddDays(-60))
            .Select(a => a.OccurredAt.AddMinutes(offset).Date).Distinct().ToListAsync(ct)).Select(DateOnly.FromDateTime).ToList();
        if (!days.Contains(today) && ProgressMath.StreakDays(days, today) is var streak and >= 2)
            list.Add(new("zap", $"Học một chút hôm nay để giữ chuỗi {streak} ngày", "/Practice"));
        return list;
    }
}
