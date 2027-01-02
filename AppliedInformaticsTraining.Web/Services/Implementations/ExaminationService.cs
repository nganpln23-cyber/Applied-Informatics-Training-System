using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>
/// Learner examinations (Member 3). Rules enforced on the server:
/// <list type="bullet">
/// <item>Expiry = StartedAt + duration, fixed at start. The browser countdown is only a display.</item>
/// <item>Answers are accepted until ExpiresAt + grace; after that the attempt is graded with what was saved.</item>
/// <item>One active attempt per learner and exam (filtered unique index + retry on conflict).</item>
/// <item>A submit "claims" the attempt with a conditional UPDATE, so a double submit grades only once.</item>
/// <item>Correct-answer flags never leave the server before the attempt is graded.</item>
/// <item>A learner sees only exams published to a class they are enrolled in (removed enrollments excluded); starting or
/// saving answers needs at least one of those classes to be writable (class and enrollment not locked).</item>
/// </list>
/// </summary>
public class ExaminationService(
    ApplicationDbContext db,
    IExamGenerationService generation,
    IGradingService grading,
    IProgressService progress,
    IAuditService audit,
    IClassAccessService classAccess,
    IOptions<ExamOptions> options,
    ILogger<ExaminationService> logger,
    TimeProvider clock) : IExaminationService
{
    private readonly ExamOptions _opt = options.Value;
    private const int PageSize = 15;

    private TimeSpan Grace => TimeSpan.FromSeconds(Math.Max(0, _opt.SubmitGraceSeconds));

    // ------------------------------------------------------------------ exam list

    public async Task<IReadOnlyList<ExamCardViewModel>> GetAvailableExamsAsync(string learnerId, CancellationToken ct = default)
    {
        var enrolled = classAccess.EnrolledClassIds(learnerId);
        var writable = classAccess.WritableClassIds(learnerId);
        var exams = await db.Exams.AsNoTracking()
            .Where(e => e.IsPublished && e.Classes.Any(c => enrolled.Contains(c.ClassId)))
            .OrderBy(e => e.Title)
            .Select(e => new
            {
                e.ExamId, e.Title, e.Description, e.DurationMinutes, e.QuestionCount, e.PassScore, e.MaxAttempts,
                Topics = e.Rules.Select(r => r.Topic!.Name).Distinct().ToList(),
                Writable = e.Classes.Any(c => writable.Contains(c.ClassId)),
                ClassCodes = e.Classes.Where(c => enrolled.Contains(c.ClassId)).Select(c => c.Class!.Code).ToList(),
                Attempts = e.Attempts.Where(a => a.LearnerId == learnerId)
                    .Select(a => new { a.AttemptId, a.Status, a.Score, a.IsPassed, a.ExpiresAt }).ToList()
            })
            .ToListAsync(ct);

        return exams.Select(e =>
        {
            var active = e.Attempts.FirstOrDefault(a => a.Status == ExamAttemptStatus.InProgress);
            var graded = e.Attempts.Where(a => a.Status != ExamAttemptStatus.InProgress).ToList();
            return new ExamCardViewModel
            {
                ExamId = e.ExamId,
                Title = e.Title,
                Description = e.Description,
                DurationMinutes = e.DurationMinutes,
                QuestionCount = e.QuestionCount,
                PassScore = e.PassScore,
                MaxAttempts = e.MaxAttempts,
                AttemptsUsed = e.Attempts.Count,
                BestScore = graded.Count == 0 ? null : graded.Max(a => a.Score),
                EverPassed = graded.Any(a => a.IsPassed == true),
                ActiveAttemptId = active?.AttemptId,
                ActiveExpiresAt = active?.ExpiresAt,
                Topics = e.Topics,
                IsReadOnly = !e.Writable,
                ClassCodes = e.ClassCodes
            };
        }).ToList();
    }

    public async Task<ExamCardViewModel?> GetExamAsync(int examId, string learnerId, CancellationToken ct = default) =>
        (await GetAvailableExamsAsync(learnerId, ct)).FirstOrDefault(e => e.ExamId == examId);

    // ------------------------------------------------------------------ start

    public async Task<(OperationResult Result, int AttemptId)> StartAsync(int examId, string learnerId, CancellationToken ct = default)
    {
        var exam = await db.Exams.AsNoTracking().Include(e => e.Rules).Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.ExamId == examId && e.IsPublished, ct);
        if (exam is null)
        {
            return (OperationResult.Fail("Đề thi này không khả dụng."), 0);
        }
        if (!await CanSeeAsync(examId, learnerId, ct))
        {
            return (OperationResult.Fail("Đề thi này không khả dụng."), 0);
        }
        if (!await CanWriteAsync(examId, learnerId, ct))
        {
            return (OperationResult.Fail(ReadOnlyMessage), 0);
        }

        // Resume the active attempt instead of starting a second one. If its time is over, grade it first.
        var active = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.ExamId == examId && a.LearnerId == learnerId && a.Status == ExamAttemptStatus.InProgress)
            .Select(a => new { a.AttemptId, a.ExpiresAt })
            .FirstOrDefaultAsync(ct);
        if (active is not null)
        {
            if (clock.GetUtcNow().UtcDateTime <= active.ExpiresAt + Grace)
            {
                return (OperationResult.Ok(), active.AttemptId);
            }
            await GradeAsync(active.AttemptId, auto: true, ct);
        }

        if (exam.MaxAttempts is { } max)
        {
            var used = await db.ExamAttempts.CountAsync(a => a.ExamId == examId && a.LearnerId == learnerId, ct);
            if (used >= max)
            {
                return (OperationResult.Fail($"Bạn đã dùng hết {max} lượt làm bài của đề này."), 0);
            }
        }

        var (generated, questions) = await generation.GenerateAsync(exam, ct);
        if (!generated.Succeeded)
        {
            return (generated, 0);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var attempt = new ExamAttempt
        {
            ExamId = exam.ExamId,
            LearnerId = learnerId,
            StartedAt = now,
            ExpiresAt = now.AddMinutes(exam.DurationMinutes),
            DurationMinutes = exam.DurationMinutes,
            PassScore = exam.PassScore,
            TotalQuestions = questions.Count,
            Status = ExamAttemptStatus.InProgress,
            Questions = questions
        };

        // Attempt + its questions + options are written in one transaction (SaveChanges is atomic).
        db.ExamAttempts.Add(attempt);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Another request started the same exam at the same moment: use the attempt it created.
            db.ChangeTracker.Clear();
            var existing = await db.ExamAttempts.AsNoTracking()
                .Where(a => a.ExamId == examId && a.LearnerId == learnerId && a.Status == ExamAttemptStatus.InProgress)
                .Select(a => a.AttemptId)
                .FirstOrDefaultAsync(ct);
            return existing > 0
                ? (OperationResult.Ok(), existing)
                : (OperationResult.Fail("Không thể bắt đầu bài thi. Vui lòng thử lại."), 0);
        }

        await audit.LogAsync(ExamAuditActions.AttemptStarted, $"Attempt #{attempt.AttemptId}", exam.Title);
        return (OperationResult.Ok(), attempt.AttemptId);
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };

    private const string ReadOnlyMessage =
        "Lớp của bạn đã khoá (hoặc bạn đang bị khoá trong lớp): chỉ xem được kết quả, không làm bài mới.";

    /// <summary>The exam is published to a class the learner is enrolled in.</summary>
    private Task<bool> CanSeeAsync(int examId, string learnerId, CancellationToken ct)
    {
        var enrolled = classAccess.EnrolledClassIds(learnerId);
        return db.ExamClasses.AnyAsync(c => c.ExamId == examId && enrolled.Contains(c.ClassId), ct);
    }

    /// <summary>One of those classes is still open for this learner (class and enrollment not locked).</summary>
    private Task<bool> CanWriteAsync(int examId, string learnerId, CancellationToken ct)
    {
        var writable = classAccess.WritableClassIds(learnerId);
        return db.ExamClasses.AnyAsync(c => c.ExamId == examId && writable.Contains(c.ClassId), ct);
    }

    // ------------------------------------------------------------------ take

    public async Task<ExamTakeViewModel?> GetTakeModelAsync(int attemptId, string learnerId, CancellationToken ct = default)
    {
        var head = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.AttemptId == attemptId && a.LearnerId == learnerId)
            .Select(a => new { a.AttemptId, a.ExamId, a.Exam!.Title, a.StartedAt, a.ExpiresAt, a.Status, a.PassScore })
            .FirstOrDefaultAsync(ct);
        if (head is null)
        {
            return null;
        }

        if (head.Status == ExamAttemptStatus.InProgress && clock.GetUtcNow().UtcDateTime > head.ExpiresAt + Grace)
        {
            await GradeAsync(attemptId, auto: true, ct);
            return new ExamTakeViewModel { AttemptId = attemptId, ExamId = head.ExamId, IsFinished = true };
        }
        if (head.Status != ExamAttemptStatus.InProgress)
        {
            return new ExamTakeViewModel { AttemptId = attemptId, ExamId = head.ExamId, IsFinished = true };
        }

        // Note: AttemptQuestionOption.IsCorrect is NOT projected - the browser never receives it.
        var questions = await db.AttemptQuestions.AsNoTracking()
            .Where(q => q.AttemptId == attemptId)
            .OrderBy(q => q.DisplayOrder)
            .Select(q => new TakeQuestionViewModel(q.AttemptQuestionId, q.DisplayOrder, q.Content, q.ImagePath, q.QuestionType,
                q.Options.OrderBy(o => o.DisplayOrder).Select(o => new TakeOptionViewModel(o.AttemptQuestionOptionId, o.Content)).ToList(),
                q.Answers.Select(a => a.AttemptQuestionOptionId).ToList(), q.TimeSpentSeconds))
            .ToListAsync(ct);

        return new ExamTakeViewModel
        {
            AttemptId = head.AttemptId,
            ExamId = head.ExamId,
            ExamTitle = head.Title,
            StartedAt = head.StartedAt,
            ExpiresAt = head.ExpiresAt,
            RemainingSeconds = Remaining(head.ExpiresAt),
            AutoSaveSeconds = Math.Clamp(_opt.AutoSaveSeconds, 5, 120),
            PassScore = head.PassScore,
            Questions = questions
        };
    }

    private int Remaining(DateTime expiresAt) => (int)Math.Max(0, Math.Ceiling((expiresAt - clock.GetUtcNow().UtcDateTime).TotalSeconds));

    // ------------------------------------------------------------------ save answers

    public async Task<SaveAnswerResult> SaveAnswersAsync(int attemptId, string learnerId, IReadOnlyDictionary<int, int[]> answers,
        CancellationToken ct = default)
    {
        var head = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.AttemptId == attemptId && a.LearnerId == learnerId)
            .Select(a => new { a.Status, a.ExpiresAt, a.ExamId })
            .FirstOrDefaultAsync(ct);
        if (head is null)
        {
            return new SaveAnswerResult(false, false, 0, "Không tìm thấy bài làm.");
        }
        if (head.Status != ExamAttemptStatus.InProgress)
        {
            return new SaveAnswerResult(false, true, 0, "Bài làm này đã được nộp.");
        }
        if (clock.GetUtcNow().UtcDateTime > head.ExpiresAt + Grace)
        {
            await GradeAsync(attemptId, auto: true, ct);
            return new SaveAnswerResult(false, true, 0, "Hết giờ. Các câu trả lời đã lưu đã được nộp.");
        }
        if (!await CanWriteAsync(head.ExamId, learnerId, ct))
        {
            return new SaveAnswerResult(false, false, Remaining(head.ExpiresAt), ReadOnlyMessage);
        }

        var error = await WriteAnswersAsync(attemptId, answers, ct);
        return error is null
            ? new SaveAnswerResult(true, false, Remaining(head.ExpiresAt))
            : new SaveAnswerResult(false, false, Remaining(head.ExpiresAt), error);
    }

    /// <summary>Replaces the selections of the given attempt questions. Returns an error message or null.</summary>
    private async Task<string?> WriteAnswersAsync(int attemptId, IReadOnlyDictionary<int, int[]> answers, CancellationToken ct)
    {
        if (answers.Count == 0)
        {
            return null;
        }

        var questionIds = answers.Keys.ToList();
        var questions = await db.AttemptQuestions
            .Where(q => q.AttemptId == attemptId && questionIds.Contains(q.AttemptQuestionId))
            .Include(q => q.Options)
            .Include(q => q.Answers)
            .ToListAsync(ct);

        if (questions.Count != questionIds.Count)
        {
            return "Có câu trả lời không thuộc lượt làm bài này.";
        }

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var q in questions)
        {
            var selected = (answers[q.AttemptQuestionId] ?? []).Distinct().ToList();
            var validIds = q.Options.Select(o => o.AttemptQuestionOptionId).ToHashSet();
            if (selected.Any(id => !validIds.Contains(id)))
            {
                return $"Câu {q.DisplayOrder}: đáp án không hợp lệ.";
            }
            if (q.QuestionType == QuestionType.SingleChoice && selected.Count > 1)
            {
                return $"Câu {q.DisplayOrder}: chỉ được chọn một đáp án.";
            }

            var current = q.Answers.Select(a => a.AttemptQuestionOptionId).ToHashSet();
            if (current.SetEquals(selected))
            {
                continue;
            }

            db.AttemptAnswers.RemoveRange(q.Answers.Where(a => !selected.Contains(a.AttemptQuestionOptionId)));
            foreach (var id in selected.Where(id => !current.Contains(id)))
            {
                db.AttemptAnswers.Add(new AttemptAnswer { AttemptQuestionId = q.AttemptQuestionId, AttemptQuestionOptionId = id, SelectedAt = now });
            }
            q.AnsweredAt = selected.Count > 0 ? now : null;
        }

        await db.SaveChangesAsync(ct);
        return null;
    }

    // ------------------------------------------------------------------ submit + grade

    public async Task<OperationResult> SubmitAsync(int attemptId, string learnerId, IReadOnlyDictionary<int, int[]>? answers,
        CancellationToken ct = default)
    {
        var head = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.AttemptId == attemptId && a.LearnerId == learnerId)
            .Select(a => new { a.Status, a.ExpiresAt, a.ExamId })
            .FirstOrDefaultAsync(ct);
        if (head is null)
        {
            return OperationResult.Fail("Không tìm thấy bài làm.");
        }
        if (head.Status != ExamAttemptStatus.InProgress)
        {
            return OperationResult.Ok(); // already graded (double submit) - just show the result
        }

        var late = clock.GetUtcNow().UtcDateTime > head.ExpiresAt + Grace;
        // Class locked during the attempt: grade what was saved before the lock, accept no new answers.
        var locked = !await CanWriteAsync(head.ExamId, learnerId, ct);
        if (!late && !locked && answers is { Count: > 0 })
        {
            var error = await WriteAnswersAsync(attemptId, answers, ct);
            if (error is not null)
            {
                return OperationResult.Fail(error);
            }
        }

        await GradeAsync(attemptId, auto: late, ct);
        return OperationResult.Ok();
    }

    public async Task<int> AutoSubmitExpiredAsync(CancellationToken ct = default)
    {
        var limit = clock.GetUtcNow().UtcDateTime - Grace;
        var expired = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.Status == ExamAttemptStatus.InProgress && a.ExpiresAt < limit)
            .OrderBy(a => a.ExpiresAt)
            .Select(a => a.AttemptId)
            .Take(50)
            .ToListAsync(ct);

        var count = 0;
        foreach (var id in expired)
        {
            try
            {
                if (await GradeAsync(id, auto: true, ct))
                {
                    count++;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Auto-submit failed for exam attempt {AttemptId}", id);
                db.ChangeTracker.Clear();
            }
        }
        return count;
    }

    /// <summary>
    /// Grades one attempt exactly once. The conditional UPDATE (Status = InProgress -> final status) is the lock:
    /// when two requests submit together only one of them changes a row and goes on to grade.
    /// </summary>
    private async Task<bool> GradeAsync(int attemptId, bool auto, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = clock.GetUtcNow().UtcDateTime;
            var finalStatus = auto ? ExamAttemptStatus.AutoSubmitted : ExamAttemptStatus.Submitted;

            var claimed = await db.ExamAttempts
                .Where(a => a.AttemptId == attemptId && a.Status == ExamAttemptStatus.InProgress)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Status, finalStatus)
                    .SetProperty(a => a.SubmittedAt, a => (DateTime?)(a.ExpiresAt < now ? a.ExpiresAt : now)), ct);
            if (claimed == 0)
            {
                await tx.RollbackAsync(ct);
                return false;
            }

            var attempt = await db.ExamAttempts
                .Include(a => a.Exam)
                .Include(a => a.Questions).ThenInclude(q => q.Options)
                .Include(a => a.Questions).ThenInclude(q => q.Answers)
                .AsSplitQuery()
                .FirstAsync(a => a.AttemptId == attemptId, ct);

            var results = new List<QuestionResultInput>(attempt.Questions.Count);
            foreach (var q in attempt.Questions)
            {
                var correct = q.Options.Where(o => o.IsCorrect).Select(o => o.AttemptQuestionOptionId).ToList();
                var selected = q.Answers.Select(a => a.AttemptQuestionOptionId).ToList();
                q.IsCorrect = grading.IsCorrect(q.QuestionType, correct, selected);
                results.Add(new QuestionResultInput(q.QuestionId, q.IsCorrect.Value, q.TimeSpentSeconds > 0 ? q.TimeSpentSeconds : null));
            }

            var score = grading.CalculateScore(results.Count(r => r.IsCorrect), attempt.Questions.Count, attempt.PassScore);
            attempt.CorrectCount = score.CorrectCount;
            attempt.Score = score.Score;
            attempt.IsPassed = score.IsPassed;
            await db.SaveChangesAsync(ct);

            // Member 5 integration: one learning activity per question, linked to this attempt.
            await progress.RecordQuestionResultsAsync(attempt.LearnerId, LearningActivitySource.Exam, results,
                sourceRefId: attempt.AttemptId, ct: ct);

            await tx.CommitAsync(ct);

            await audit.LogAsync(auto ? ExamAuditActions.AttemptAutoSubmitted : ExamAuditActions.AttemptSubmitted,
                $"Attempt #{attempt.AttemptId}",
                $"{attempt.Exam!.Title}: {score.CorrectCount}/{score.TotalQuestions} ({score.Score}%)"
                + (attempt.TabSwitchCount > 0 ? $", rời tab {attempt.TabSwitchCount} lần" : ""),
                userId: auto ? attempt.LearnerId : null);
            return true;
        });
    }

    // ------------------------------------------------------------------ result + history

    public async Task<AttemptReviewViewModel?> GetResultAsync(int attemptId, string learnerId, CancellationToken ct = default)
    {
        var owns = await db.ExamAttempts.AsNoTracking().AnyAsync(a => a.AttemptId == attemptId && a.LearnerId == learnerId, ct);
        return owns ? await AttemptReviewBuilder.BuildAsync(db, attemptId, forStaff: false, ct) : null;
    }

    public async Task<AttemptHistoryViewModel> GetHistoryAsync(string learnerId, AttemptListFilter filter, CancellationToken ct = default)
    {
        var query = db.ExamAttempts.AsNoTracking().Where(a => a.LearnerId == learnerId);
        if (filter.ExamId is { } examId)
        {
            query = query.Where(a => a.ExamId == examId);
        }
        if (filter.Status is { } status)
        {
            query = query.Where(a => a.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(a => a.Exam!.Title.Contains(s));
        }

        var rows = query.OrderByDescending(a => a.StartedAt).Select(a => new AttemptRow(a.AttemptId, a.ExamId, a.Exam!.Title,
            a.Learner!.FullName, a.StartedAt, a.SubmittedAt, a.Status, a.TotalQuestions, a.CorrectCount, a.Score, a.IsPassed,
            a.TabSwitchCount));
        var page = await PaginatedList<AttemptRow>.CreateAsync(rows, filter.Page, PageSize);

        var exams = await db.ExamAttempts.AsNoTracking().Where(a => a.LearnerId == learnerId)
            .Select(a => new { a.ExamId, a.Exam!.Title }).Distinct().OrderBy(e => e.Title).ToListAsync(ct);

        return new AttemptHistoryViewModel
        {
            Filter = filter,
            Items = page.Map(r => r.ToViewModel()),
            Exams = exams.Select(e => (e.ExamId, e.Title)).ToList()
        };
    }

    public async Task RecordTimesAsync(int attemptId, string learnerId, IReadOnlyDictionary<int, int>? times, CancellationToken ct = default)
    {
        if (times is null || times.Count == 0) return;
        var attempt = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.AttemptId == attemptId && a.LearnerId == learnerId && a.Status == ExamAttemptStatus.InProgress)
            .Select(a => new { a.StartedAt, a.ExpiresAt }).FirstOrDefaultAsync(ct);
        if (attempt is null) return;

        var now = clock.GetUtcNow().UtcDateTime;
        var budget = (int)Math.Max(0, ((now < attempt.ExpiresAt ? now : attempt.ExpiresAt) - attempt.StartedAt).TotalSeconds) + 2;
        var questions = await db.AttemptQuestions.Where(q => q.AttemptId == attemptId).ToListAsync(ct);
        // The browser reports running totals. They only grow, and together they cannot exceed the time since the start.
        budget -= questions.Sum(q => q.TimeSpentSeconds);
        foreach (var q in questions)
        {
            if (!times.TryGetValue(q.AttemptQuestionId, out var seconds) || seconds <= q.TimeSpentSeconds || budget <= 0) continue;
            var added = Math.Min(seconds - q.TimeSpentSeconds, budget);
            q.TimeSpentSeconds += added;
            budget -= added;
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Counts the tab switch on the attempt and writes one integrity log entry (with its time) per event.</summary>
    public async Task LogTabHiddenAsync(int attemptId, string learnerId, CancellationToken ct = default)
    {
        var updated = await db.ExamAttempts
            .Where(a => a.AttemptId == attemptId && a.LearnerId == learnerId && a.Status == ExamAttemptStatus.InProgress)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.TabSwitchCount, a => a.TabSwitchCount + 1), ct);
        if (updated > 0)
        {
            var count = await db.ExamAttempts.Where(a => a.AttemptId == attemptId).Select(a => a.TabSwitchCount).FirstAsync(ct);
            await audit.LogAsync(ExamAuditActions.AttemptTabHidden, $"Attempt #{attemptId}", $"Lần {count}");
        }
    }

    public async Task LogReconnectedAsync(int attemptId, string learnerId, int offlineSeconds, CancellationToken ct = default)
    {
        var active = await db.ExamAttempts.AnyAsync(a => a.AttemptId == attemptId && a.LearnerId == learnerId
                                                         && a.Status == ExamAttemptStatus.InProgress, ct);
        if (active)
        {
            var seconds = Math.Clamp(offlineSeconds, 0, 24 * 3600);
            await audit.LogAsync(ExamAuditActions.AttemptReconnected, $"Attempt #{attemptId}", $"Mất kết nối khoảng {seconds} giây");
        }
    }
}
