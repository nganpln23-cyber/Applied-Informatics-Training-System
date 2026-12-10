using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>Audit action names for Member 3 (written through Member 1's IAuditService).</summary>
public static class ExamAuditActions
{
    public const string ExamCreated = "Exam created";
    public const string ExamUpdated = "Exam updated";
    public const string ExamPublishChanged = "Exam publish status changed";
    public const string ExamDeleted = "Exam deleted";
    public const string AttemptStarted = "Exam attempt started";
    public const string AttemptSubmitted = "Exam attempt submitted";
    public const string AttemptAutoSubmitted = "Exam attempt auto-submitted";
}

/// <summary>Exam configuration (Member 3). Instructors manage their own exams; administrators manage all exams.</summary>
public class ExamManagementService(
    ApplicationDbContext db,
    IExamGenerationService generation,
    IAuditService audit) : IExamManagementService
{
    private const int PageSize = 15;

    private IQueryable<Exam> Manageable(string userId, bool isAdmin) =>
        isAdmin ? db.Exams : db.Exams.Where(e => e.CreatedById == userId);

    public async Task<PaginatedList<ExamListItemViewModel>> GetExamsAsync(ExamListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var query = Manageable(userId, isAdmin).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(e => e.Title.Contains(s));
        }
        if (filter.Published is { } published)
        {
            query = query.Where(e => e.IsPublished == published);
        }

        var projected = query
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new ExamListItemViewModel(e.ExamId, e.Title, e.DurationMinutes, e.QuestionCount, e.PassScore,
                e.IsPublished, e.Rules.Count, e.Attempts.Count, e.CreatedBy!.FullName, e.CreatedAt));

        return await PaginatedList<ExamListItemViewModel>.CreateAsync(projected, filter.Page, PageSize);
    }

    public async Task<ExamFormViewModel> NewFormAsync(CancellationToken ct = default)
    {
        var form = new ExamFormViewModel();
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task<ExamFormViewModel?> GetFormAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).AsNoTracking()
            .Include(e => e.Rules)
            .FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return null;
        }

        var form = new ExamFormViewModel
        {
            ExamId = exam.ExamId,
            Title = exam.Title,
            Description = exam.Description,
            DurationMinutes = exam.DurationMinutes,
            PassScore = exam.PassScore,
            MaxAttempts = exam.MaxAttempts,
            ShuffleQuestions = exam.ShuffleQuestions,
            ShuffleOptions = exam.ShuffleOptions,
            ShowAnswersAfterSubmit = exam.ShowAnswersAfterSubmit,
            IsPublished = exam.IsPublished,
            Rules = exam.Rules.OrderBy(r => r.RuleId)
                .Select(r => new ExamRuleInput { TopicId = r.TopicId, Difficulty = r.Difficulty, QuestionCount = r.QuestionCount })
                .ToList(),
            AttemptCount = await db.ExamAttempts.CountAsync(a => a.ExamId == examId, ct)
        };
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task FillLookupsAsync(ExamFormViewModel form, CancellationToken ct = default)
    {
        var topics = await db.Topics.AsNoTracking()
            .Where(t => t.IsActive && t.Module!.IsActive)
            .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Select(t => new { t.TopicId, Name = t.Module!.Name + " / " + t.Name })
            .ToListAsync(ct);

        var available = await generation.GetAvailabilityAsync(topics.Select(t => t.TopicId), ct);
        form.Topics = topics.Select(t =>
        {
            var a = available.GetValueOrDefault(t.TopicId);
            return new TopicOption(t.TopicId, t.Name, new TopicAvailabilityItem(a?.Easy ?? 0, a?.Medium ?? 0, a?.Hard ?? 0));
        }).ToList();
        form.Rules ??= [];
    }

    private async Task<OperationResult> ValidateAsync(ExamFormViewModel form, CancellationToken ct)
    {
        form.Rules = (form.Rules ?? []).Where(r => r.TopicId > 0).ToList();
        var specs = form.Rules.Select(r => new ExamRuleSpec(r.TopicId, r.Difficulty, r.QuestionCount)).ToList();
        if (specs.Count == 0)
        {
            return OperationResult.Fail("Rules", "Add at least one topic rule to the exam matrix.");
        }

        // A draft only needs a well-formed matrix; publishing also needs enough published questions.
        return await generation.ValidateMatrixAsync(specs, requireAvailability: form.IsPublished, ct);
    }

    public async Task<(OperationResult Result, int ExamId)> CreateAsync(ExamFormViewModel form, string userId,
        CancellationToken ct = default)
    {
        var valid = await ValidateAsync(form, ct);
        if (!valid.Succeeded)
        {
            return (valid, 0);
        }

        var exam = new Exam { CreatedById = userId, CreatedAt = DateTime.UtcNow };
        Apply(exam, form);
        db.Exams.Add(exam);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamCreated, $"Exam #{exam.ExamId}", exam.Title);
        return (OperationResult.Ok(), exam.ExamId);
    }

    public async Task<OperationResult> UpdateAsync(int examId, ExamFormViewModel form, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).Include(e => e.Rules).FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return OperationResult.Fail("Exam not found or you are not allowed to edit it.");
        }

        var valid = await ValidateAsync(form, ct);
        if (!valid.Succeeded)
        {
            return valid;
        }

        // Existing attempts keep their own question snapshots, so editing the matrix is safe.
        db.ExamTopicRules.RemoveRange(exam.Rules);
        exam.Rules.Clear();
        Apply(exam, form);
        exam.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamUpdated, $"Exam #{exam.ExamId}", exam.Title);
        return OperationResult.Ok();
    }

    private static void Apply(Exam exam, ExamFormViewModel form)
    {
        exam.Title = form.Title.Trim();
        exam.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
        exam.DurationMinutes = form.DurationMinutes;
        exam.PassScore = form.PassScore;
        exam.MaxAttempts = form.MaxAttempts;
        exam.ShuffleQuestions = form.ShuffleQuestions;
        exam.ShuffleOptions = form.ShuffleOptions;
        exam.ShowAnswersAfterSubmit = form.ShowAnswersAfterSubmit;
        exam.IsPublished = form.IsPublished;
        foreach (var r in form.Rules)
        {
            exam.Rules.Add(new ExamTopicRule { TopicId = r.TopicId, Difficulty = r.Difficulty, QuestionCount = r.QuestionCount });
        }
        exam.QuestionCount = form.Rules.Sum(r => r.QuestionCount);
    }

    public async Task<OperationResult> TogglePublishAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).Include(e => e.Rules).FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return OperationResult.Fail("Exam not found or you are not allowed to change it.");
        }

        if (!exam.IsPublished)
        {
            var check = await generation.ValidateMatrixAsync(
                exam.Rules.Select(r => new ExamRuleSpec(r.TopicId, r.Difficulty, r.QuestionCount)).ToList(), ct: ct);
            if (!check.Succeeded)
            {
                return OperationResult.Fail("Cannot publish: " + check.Errors[0].Message);
            }
        }

        exam.IsPublished = !exam.IsPublished;
        exam.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamPublishChanged, $"Exam #{exam.ExamId}",
            exam.IsPublished ? "Published" : "Unpublished");
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return OperationResult.Fail("Exam not found or you are not allowed to delete it.");
        }
        if (await db.ExamAttempts.AnyAsync(a => a.ExamId == examId, ct))
        {
            return OperationResult.Fail("This exam already has attempts. Unpublish it instead of deleting it, so learner results are kept.");
        }

        db.Exams.Remove(exam);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamDeleted, $"Exam #{examId}", exam.Title);
        return OperationResult.Ok();
    }

    public async Task<ExamAttemptsViewModel?> GetAttemptsAsync(int examId, AttemptListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).AsNoTracking()
            .Select(e => new { e.ExamId, e.Title, e.PassScore })
            .FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return null;
        }

        var all = db.ExamAttempts.AsNoTracking().Where(a => a.ExamId == examId);
        var graded = all.Where(a => a.Status != ExamAttemptStatus.InProgress);
        var gradedCount = await graded.CountAsync(ct);
        var average = gradedCount == 0 ? (decimal?)null : await graded.AverageAsync(a => a.Score ?? 0, ct);
        var passed = await graded.CountAsync(a => a.IsPassed == true, ct);

        var query = all;
        if (filter.Status is { } status)
        {
            query = query.Where(a => a.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(a => a.Learner!.FullName.Contains(s) || a.Learner.UserName!.Contains(s) || a.Learner.Email!.Contains(s));
        }

        var rows = query.OrderByDescending(a => a.StartedAt).Select(a => new AttemptRow(a.AttemptId, a.ExamId, a.Exam!.Title,
            a.Learner!.FullName, a.StartedAt, a.SubmittedAt, a.Status, a.TotalQuestions, a.CorrectCount, a.Score, a.IsPassed,
            a.TabSwitchCount));

        var page = await PaginatedList<AttemptRow>.CreateAsync(rows, filter.Page, PageSize);

        return new ExamAttemptsViewModel
        {
            ExamId = exam.ExamId,
            ExamTitle = exam.Title,
            PassScore = exam.PassScore,
            Filter = filter,
            Items = page.Map(r => r.ToViewModel()),
            Graded = gradedCount,
            AverageScore = average is null ? null : Math.Round(average.Value, 1),
            PassRate = gradedCount == 0 ? null : Math.Round(passed * 100.0 / gradedCount, 1),
            InProgress = await all.CountAsync(a => a.Status == ExamAttemptStatus.InProgress, ct)
        };
    }

    public async Task<AttemptReviewViewModel?> GetAttemptReviewAsync(int attemptId, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var allowed = await db.ExamAttempts.AsNoTracking()
            .AnyAsync(a => a.AttemptId == attemptId && (isAdmin || a.Exam!.CreatedById == userId), ct);
        return allowed ? await AttemptReviewBuilder.BuildAsync(db, attemptId, forStaff: true, ct) : null;
    }
}

/// <summary>Flat row used inside EF projections (records with computed members cannot be translated).</summary>
internal record AttemptRow(int AttemptId, int ExamId, string ExamTitle, string LearnerName, DateTime StartedAt,
    DateTime? SubmittedAt, ExamAttemptStatus Status, int TotalQuestions, int? CorrectCount, decimal? Score, bool? IsPassed,
    int TabSwitchCount)
{
    public AttemptRowViewModel ToViewModel() => new(AttemptId, ExamId, ExamTitle, LearnerName, StartedAt, SubmittedAt, Status,
        (int)Math.Max(0, ((SubmittedAt ?? DateTime.UtcNow) - StartedAt).TotalSeconds), TotalQuestions, CorrectCount, Score,
        IsPassed, TabSwitchCount);
}

/// <summary>Builds the question-by-question review of a finished attempt from its snapshots.</summary>
internal static class AttemptReviewBuilder
{
    public static async Task<AttemptReviewViewModel?> BuildAsync(ApplicationDbContext db, int attemptId, bool forStaff,
        CancellationToken ct)
    {
        var attempt = await db.ExamAttempts.AsNoTracking()
            .Include(a => a.Exam)
            .Include(a => a.Learner)
            .Include(a => a.Questions).ThenInclude(q => q.Options)
            .Include(a => a.Questions).ThenInclude(q => q.Answers)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.AttemptId == attemptId, ct);
        if (attempt is null || attempt.Status == ExamAttemptStatus.InProgress)
        {
            return null;
        }

        var showAnswers = forStaff || attempt.Exam!.ShowAnswersAfterSubmit;
        return new AttemptReviewViewModel
        {
            AttemptId = attempt.AttemptId,
            ExamId = attempt.ExamId,
            ExamTitle = attempt.Exam!.Title,
            LearnerName = attempt.Learner?.FullName ?? "",
            LearnerEmail = attempt.Learner?.Email,
            StartedAt = attempt.StartedAt,
            SubmittedAt = attempt.SubmittedAt,
            Status = attempt.Status,
            DurationSeconds = attempt.DurationSeconds,
            TotalQuestions = attempt.TotalQuestions,
            CorrectCount = attempt.CorrectCount ?? 0,
            Score = attempt.Score ?? 0,
            PassScore = attempt.PassScore,
            IsPassed = attempt.IsPassed == true,
            TabSwitchCount = attempt.TabSwitchCount,
            ShowAnswers = showAnswers,
            ForStaff = forStaff,
            Questions = attempt.Questions.OrderBy(q => q.DisplayOrder).Select(q =>
            {
                var selected = q.Answers.Select(a => a.AttemptQuestionOptionId).ToHashSet();
                return new ReviewQuestionViewModel(q.DisplayOrder, q.QuestionId, q.Content, q.ImagePath, q.QuestionType,
                    q.Difficulty, showAnswers ? q.Explanation : null, q.IsCorrect == true, selected.Count > 0,
                    q.Options.OrderBy(o => o.DisplayOrder)
                        .Select(o => new ReviewOptionViewModel(o.AttemptQuestionOptionId, o.Content,
                            showAnswers && o.IsCorrect, selected.Contains(o.AttemptQuestionOptionId)))
                        .ToList());
            }).ToList()
        };
    }
}
