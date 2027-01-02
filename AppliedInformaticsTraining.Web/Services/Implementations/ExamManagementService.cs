using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>Audit action names for Member 3 (written through Member 1's IAuditService).</summary>
public static class ExamAuditActions
{
    public const string ExamCreated = "Exam created";
    public const string ExamUpdated = "Exam updated";
    public const string ExamPublishChanged = "Exam publish status changed";
    public const string ExamDeleted = "Exam deleted";
    public const string ExamAssigned = "Exam assigned";
    public const string ExamSubmitted = "Exam submitted for review";
    public const string ExamWithdrawn = "Exam withdrawn";
    public const string ExamReviewerAssigned = "Exam reviewer assigned";
    public const string ExamApproved = "Exam approved";
    public const string ExamRejected = "Exam rejected";
    public const string ExamPublished = "Exam published";
    public const string ExamUnpublished = "Exam unpublished";
    public const string ExamReopened = "Exam reopened";
    public const string AttemptStarted = "Exam attempt started";
    public const string AttemptSubmitted = "Exam attempt submitted";
    public const string AttemptAutoSubmitted = "Exam attempt auto-submitted";
    public const string AttemptTabHidden = "Exam tab hidden";
    public const string AttemptReconnected = "Exam attempt reconnected";
}

/// <summary>
/// Exam configuration and approval workflow (B5, Member 3).
/// Nháp → Chờ duyệt → Đã duyệt / Bị từ chối → Đã phát hành. Rules are enforced here, not in the views.
/// </summary>
public class ExamManagementService(
    ApplicationDbContext db,
    IExamGenerationService generation,
    IAuditService audit,
    UserManager<ApplicationUser> users,
    IWebHostEnvironment env,
    TimeProvider clock) : IExamManagementService
{
    private const int PageSize = 15;
    private static readonly string[] AttachmentExtensions = [".pdf", ".docx"];

    // ------------------------------------------------------------------ permission helpers

    /// <summary>Exams the user may edit / submit: own or assigned for an instructor, all for an Admin.</summary>
    private IQueryable<Exam> Manageable(string userId, bool isAdmin) =>
        isAdmin ? db.Exams : db.Exams.Where(e => e.CreatedById == userId || e.AssignedToId == userId);

    /// <summary>Exams the user may open: manageable ones plus those they were delegated to review.</summary>
    private IQueryable<Exam> Visible(string userId, bool isAdmin) =>
        isAdmin ? db.Exams : db.Exams.Where(e => e.CreatedById == userId || e.AssignedToId == userId || e.ReviewerId == userId);

    private static bool IsEditable(ExamStatus status) => status is ExamStatus.Draft or ExamStatus.Rejected;

    /// <summary>
    /// The author is the person who prepared the content: the assigned instructor (way 1, the Admin who assigned it may
    /// approve it) or otherwise the creator (way 2, or an Admin who uploaded the exam). Authors never approve their own exam.
    /// </summary>
    private static string AuthorOf(Exam exam) => exam.AssignedToId ?? exam.CreatedById;

    private static bool IsAuthor(Exam exam, string userId) => AuthorOf(exam) == userId;

    private static bool CanManage(Exam exam, string userId, bool isAdmin) => isAdmin || IsAuthor(exam, userId);

    /// <summary>Why the user cannot approve / reject the exam, or null when they can.</summary>
    private static string? ReviewBlockedReason(Exam exam, string userId, bool isAdmin)
    {
        if (exam.Status != ExamStatus.PendingReview) return "Đề thi không ở trạng thái chờ duyệt.";
        if (IsAuthor(exam, userId)) return "Bạn là người tạo / soạn đề này nên không được tự duyệt.";
        if (!isAdmin && exam.ReviewerId != userId) return "Bạn không được giao duyệt đề này.";
        return null;
    }

    private void Log(Exam exam, ExamReviewAction action, ExamStatus from, string actorId, string? targetUserId = null,
        string? note = null) =>
        exam.History.Add(new ExamReviewHistory
        {
            Action = action,
            FromStatus = from,
            ToStatus = exam.Status,
            ActorId = actorId,
            TargetUserId = targetUserId,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            At = clock.GetUtcNow().UtcDateTime
        });

    private static OperationResult NotFoundResult() => OperationResult.Fail("Không tìm thấy đề thi hoặc bạn không có quyền thực hiện thao tác này.");

    private async Task<List<SelectListItem>> ActiveInstructorsAsync(params string?[] exclude)
    {
        var list = await users.GetUsersInRoleAsync(AppRoles.Instructor);
        return list.Where(u => u.IsActive && !exclude.Contains(u.Id))
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem($"{u.FullName} ({u.UserName})", u.Id))
            .ToList();
    }

    private async Task<bool> IsActiveInstructorAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is { IsActive: true } && await users.IsInRoleAsync(user, AppRoles.Instructor);
    }

    // ------------------------------------------------------------------ lists

    private static IQueryable<ExamListItemViewModel> Project(IQueryable<Exam> query) =>
        query.Select(e => new ExamListItemViewModel(e.ExamId, e.Title, e.DurationMinutes, e.QuestionCount, e.PassScore,
            e.Status, e.SelectionMode, e.Rules.Count, e.Attempts.Count, e.CreatedBy!.FullName,
            e.AssignedTo != null ? e.AssignedTo.FullName : null, e.Reviewer != null ? e.Reviewer.FullName : null,
            e.CreatedAt, e.DueDate, e.AttachmentPath != null));

    public async Task<PaginatedList<ExamListItemViewModel>> GetExamsAsync(ExamListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var query = Manageable(userId, isAdmin).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(e => e.Title.Contains(s));
        }
        if (filter.Status is { } status)
        {
            query = query.Where(e => e.Status == status);
        }

        return await PaginatedList<ExamListItemViewModel>.CreateAsync(Project(query.OrderByDescending(e => e.CreatedAt)),
            filter.Page, PageSize);
    }

    private IQueryable<Exam> ReviewQueue(string userId, bool isAdmin) =>
        db.Exams.AsNoTracking().Where(e => e.Status == ExamStatus.PendingReview
                                           && (e.AssignedToId ?? e.CreatedById) != userId
                                           && (isAdmin || e.ReviewerId == userId));

    public async Task<PaginatedList<ExamListItemViewModel>> GetReviewQueueAsync(string userId, bool isAdmin, int page,
        CancellationToken ct = default) =>
        await PaginatedList<ExamListItemViewModel>.CreateAsync(
            Project(ReviewQueue(userId, isAdmin).OrderBy(e => e.SubmittedAt)), page, PageSize);

    public Task<int> CountReviewQueueAsync(string userId, bool isAdmin, CancellationToken ct = default) =>
        ReviewQueue(userId, isAdmin).CountAsync(ct);

    // ------------------------------------------------------------------ form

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
            .Include(e => e.Questions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null || !IsEditable(exam.Status))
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
            SelectionMode = exam.SelectionMode,
            Rules = exam.Rules.OrderBy(r => r.RuleId)
                .Select(r => new ExamRuleInput { TopicId = r.TopicId, Difficulty = r.Difficulty, QuestionCount = r.QuestionCount })
                .ToList(),
            QuestionIds = exam.Questions.OrderBy(q => q.DisplayOrder).Select(q => q.QuestionId).ToList(),
            Status = exam.Status,
            RejectReason = exam.RejectReason,
            AssignmentNote = exam.AssignmentNote,
            DueDate = exam.DueDate,
            CurrentAttachmentName = exam.AttachmentName,
            AttemptCount = await db.ExamAttempts.CountAsync(a => a.ExamId == examId, ct)
        };
        if (form.Rules.Count == 0) form.Rules.Add(new ExamRuleInput());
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
        form.QuestionBank = await generation.GetPickableQuestionsAsync(ct);
        form.Rules ??= [];
        form.QuestionIds ??= [];
        if (form.ExamId is { } id)
        {
            var e = await db.Exams.AsNoTracking().Where(x => x.ExamId == id)
                .Select(x => new { x.Status, x.RejectReason, x.AssignmentNote, x.DueDate, x.AttachmentName }).FirstOrDefaultAsync(ct);
            if (e is not null)
            {
                form.Status = e.Status;
                form.RejectReason = e.RejectReason;
                form.AssignmentNote = e.AssignmentNote;
                form.DueDate = e.DueDate;
                form.CurrentAttachmentName = e.AttachmentName;
            }
        }
    }

    /// <summary>Checks the questions part of the form. Drafts need a well-formed set; submitting needs it to be fillable now.</summary>
    private async Task<OperationResult> ValidateContentAsync(ExamFormViewModel form, bool requireAvailability, CancellationToken ct)
    {
        if (form.SelectionMode == ExamSelectionMode.Manual)
        {
            form.QuestionIds = (form.QuestionIds ?? []).Distinct().ToList();
            return await generation.ValidateManualAsync(form.QuestionIds, requireAvailability, ct);
        }

        form.Rules = (form.Rules ?? []).Where(r => r.TopicId > 0).ToList();
        var specs = form.Rules.Select(r => new ExamRuleSpec(r.TopicId, r.Difficulty, r.QuestionCount)).ToList();
        return await generation.ValidateMatrixAsync(specs, requireAvailability, ct);
    }

    private async Task<OperationResult> ValidateContentAsync(Exam exam, CancellationToken ct) =>
        exam.SelectionMode == ExamSelectionMode.Manual
            ? await generation.ValidateManualAsync(exam.Questions.Select(q => q.QuestionId).ToList(), ct: ct)
            : await generation.ValidateMatrixAsync(
                exam.Rules.Select(r => new ExamRuleSpec(r.TopicId, r.Difficulty, r.QuestionCount)).ToList(), ct: ct);

    /// <summary>Stores a new attachment (or removes the current one) before the exam is saved.</summary>
    private async Task<OperationResult> ApplyAttachmentAsync(Exam exam, ExamFormViewModel form)
    {
        var root = FileUploadHelper.PrivateRoot(env);
        if (form.Attachment is { Length: > 0 })
        {
            var (ok, error, path, name) = await FileUploadHelper.SaveFileAsync(form.Attachment, "exams", root, AttachmentExtensions);
            if (!ok)
            {
                return OperationResult.Fail(nameof(form.Attachment), error);
            }
            FileUploadHelper.DeleteFile(exam.AttachmentPath, root);
            exam.AttachmentPath = path;
            exam.AttachmentName = name;
        }
        else if (form.RemoveAttachment && exam.AttachmentPath is not null)
        {
            FileUploadHelper.DeleteFile(exam.AttachmentPath, root);
            exam.AttachmentPath = null;
            exam.AttachmentName = null;
        }
        return OperationResult.Ok();
    }

    public async Task<(OperationResult Result, int ExamId)> CreateAsync(ExamFormViewModel form, string userId,
        CancellationToken ct = default)
    {
        var valid = await ValidateContentAsync(form, requireAvailability: false, ct);
        if (!valid.Succeeded)
        {
            return (valid, 0);
        }

        var exam = new Exam { CreatedById = userId, CreatedAt = clock.GetUtcNow().UtcDateTime, Status = ExamStatus.Draft };
        var file = await ApplyAttachmentAsync(exam, form);
        if (!file.Succeeded)
        {
            return (file, 0);
        }
        Apply(exam, form);
        Log(exam, ExamReviewAction.Created, ExamStatus.Draft, userId);
        db.Exams.Add(exam);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamCreated, $"Exam #{exam.ExamId}", exam.Title);
        return (OperationResult.Ok(), exam.ExamId);
    }

    public async Task<OperationResult> UpdateAsync(int examId, ExamFormViewModel form, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).Include(e => e.Rules).Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return NotFoundResult();
        }
        if (!IsEditable(exam.Status))
        {
            return OperationResult.Fail($"Đề thi đang ở trạng thái \"{exam.Status.ToDisplay()}\" nên không sửa được. "
                                        + "Chỉ sửa được đề Nháp hoặc Bị từ chối.");
        }

        var valid = await ValidateContentAsync(form, requireAvailability: false, ct);
        if (!valid.Succeeded)
        {
            return valid;
        }
        var file = await ApplyAttachmentAsync(exam, form);
        if (!file.Succeeded)
        {
            return file;
        }

        // Existing attempts keep their own question snapshots, so editing the questions is safe.
        db.ExamTopicRules.RemoveRange(exam.Rules);
        exam.Rules.Clear();
        db.ExamQuestions.RemoveRange(exam.Questions);
        exam.Questions.Clear();
        Apply(exam, form);
        exam.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        Log(exam, ExamReviewAction.Edited, exam.Status, userId);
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
        exam.SelectionMode = form.SelectionMode;
        if (form.SelectionMode == ExamSelectionMode.Manual)
        {
            var order = 1;
            foreach (var id in form.QuestionIds.Distinct())
            {
                exam.Questions.Add(new ExamQuestion { QuestionId = id, DisplayOrder = order++ });
            }
            exam.QuestionCount = exam.Questions.Count;
        }
        else
        {
            foreach (var r in form.Rules)
            {
                exam.Rules.Add(new ExamTopicRule { TopicId = r.TopicId, Difficulty = r.Difficulty, QuestionCount = r.QuestionCount });
            }
            exam.QuestionCount = form.Rules.Sum(r => r.QuestionCount);
        }
    }

    // ------------------------------------------------------------------ way 1: Admin assigns an instructor

    public async Task<ExamAssignViewModel> NewAssignFormAsync(CancellationToken ct = default)
    {
        var form = new ExamAssignViewModel { DueDate = clock.GetLocalNow().Date.AddDays(7) };
        await FillAssignLookupsAsync(form, ct);
        return form;
    }

    public async Task FillAssignLookupsAsync(ExamAssignViewModel form, CancellationToken ct = default) =>
        form.Instructors = await ActiveInstructorsAsync();

    public async Task<(OperationResult Result, int ExamId)> AssignAsync(ExamAssignViewModel form, string adminId,
        CancellationToken ct = default)
    {
        if (!await IsActiveInstructorAsync(form.AssignedToId))
        {
            return (OperationResult.Fail(nameof(form.AssignedToId), "Giảng viên được chọn không hợp lệ hoặc đang bị khoá."), 0);
        }
        if (form.DueDate is { } due && due.Date < clock.GetLocalNow().Date)
        {
            return (OperationResult.Fail(nameof(form.DueDate), "Hạn nộp đề không được ở trong quá khứ."), 0);
        }

        var exam = new Exam
        {
            Title = form.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
            CreatedById = adminId,
            AssignedToId = form.AssignedToId,
            AssignedById = adminId,
            AssignmentNote = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim(),
            DueDate = form.DueDate?.Date,
            Status = ExamStatus.Draft,
            QuestionCount = 0
        };
        Log(exam, ExamReviewAction.Assigned, ExamStatus.Draft, adminId, form.AssignedToId, exam.AssignmentNote);
        db.Exams.Add(exam);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamAssigned, $"Exam #{exam.ExamId}", $"{exam.Title} → {form.AssignedToId}");
        return (OperationResult.Ok(), exam.ExamId);
    }

    // ------------------------------------------------------------------ details

    public async Task<ExamDetailsViewModel?> GetDetailsAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await Visible(userId, isAdmin).AsNoTracking()
            .Include(e => e.CreatedBy).Include(e => e.AssignedTo).Include(e => e.Reviewer).Include(e => e.ReviewedBy)
            .Include(e => e.Rules).ThenInclude(r => r.Topic)
            .Include(e => e.Questions).ThenInclude(q => q.Question!).ThenInclude(q => q.Topic)
            .Include(e => e.Classes).ThenInclude(c => c.Class)
            .Include(e => e.History).ThenInclude(h => h.Actor)
            .Include(e => e.History).ThenInclude(h => h.TargetUser)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return null;
        }

        var attempts = await db.ExamAttempts.CountAsync(a => a.ExamId == examId, ct);
        var manage = CanManage(exam, userId, isAdmin);
        var editable = IsEditable(exam.Status);
        var reviewBlocked = ReviewBlockedReason(exam, userId, isAdmin);
        var can = new ExamPermissions(
            CanEdit: manage && editable,
            CanSubmit: manage && editable,
            CanWithdraw: manage && exam.Status == ExamStatus.PendingReview,
            CanReview: reviewBlocked is null,
            CanAssignReviewer: isAdmin && exam.Status is ExamStatus.Draft or ExamStatus.PendingReview or ExamStatus.Rejected,
            CanPublish: (isAdmin || manage) && exam.Status is ExamStatus.Approved or ExamStatus.Published,
            CanUnpublish: isAdmin && exam.Status == ExamStatus.Published,
            CanReopen: manage && exam.Status == ExamStatus.Approved,
            CanDelete: manage && editable && attempts == 0,
            ReviewBlockedReason: exam.Status == ExamStatus.PendingReview ? reviewBlocked : null);

        var today = clock.GetLocalNow().Date;
        var selected = exam.Classes.Select(c => c.ClassId).ToHashSet();
        var classOptions = can.CanPublish
            ? (await db.Classes.AsNoTracking().Where(c => isAdmin || c.InstructorId == userId).OrderByDescending(c => c.StartDate)
                .Select(c => new { c.ClassId, c.Code, c.Name, c.LockMode, c.EndDate }).ToListAsync(ct))
                .Select(c => new ExamClassOption(c.ClassId, c.Code, c.Name, ClassLockRules.IsLocked(c.LockMode, c.EndDate, today),
                    selected.Contains(c.ClassId)))
                .ToList()
            : [];

        return new ExamDetailsViewModel
        {
            ExamId = exam.ExamId,
            Title = exam.Title,
            Description = exam.Description,
            DurationMinutes = exam.DurationMinutes,
            QuestionCount = exam.QuestionCount,
            PassScore = exam.PassScore,
            MaxAttempts = exam.MaxAttempts,
            Status = exam.Status,
            SelectionMode = exam.SelectionMode,
            CreatedBy = exam.CreatedBy?.FullName ?? "",
            CreatedAt = exam.CreatedAt,
            AssignedTo = exam.AssignedTo?.FullName,
            AssignmentNote = exam.AssignmentNote,
            DueDate = exam.DueDate,
            Reviewer = exam.Reviewer?.FullName,
            ReviewerId = exam.ReviewerId,
            ReviewedBy = exam.ReviewedBy?.FullName,
            ReviewedAt = exam.ReviewedAt,
            RejectReason = exam.RejectReason,
            SubmittedAt = exam.SubmittedAt,
            PublishedAt = exam.PublishedAt,
            AttachmentName = exam.AttachmentName,
            AttemptCount = attempts,
            IsAdmin = isAdmin,
            Rules = exam.Rules.OrderBy(r => r.RuleId)
                .Select(r => new ExamRuleRow(r.Topic?.Name ?? "", r.Difficulty, r.QuestionCount)).ToList(),
            Questions = exam.Questions.OrderBy(q => q.DisplayOrder)
                .Select((q, i) => new ExamQuestionRow(i + 1, q.QuestionId, q.Question?.Topic?.Name ?? "", q.Question?.Content ?? "",
                    q.Question?.Difficulty ?? QuestionDifficulty.Easy)).ToList(),
            History = exam.History.OrderBy(h => h.At).ThenBy(h => h.Id)
                .Select(h => new ExamHistoryRow(h.At, h.Action, h.FromStatus, h.ToStatus, h.Actor?.FullName ?? "",
                    h.TargetUser?.FullName, h.Note)).ToList(),
            PublishedClasses = exam.Classes.Select(c => c.Class?.Code ?? "").OrderBy(c => c).ToList(),
            ClassOptions = classOptions,
            ReviewerOptions = can.CanAssignReviewer ? await ActiveInstructorsAsync(AuthorOf(exam)) : [],
            Can = can
        };
    }

    // ------------------------------------------------------------------ workflow

    private Task<Exam?> LoadAsync(int examId, CancellationToken ct) =>
        db.Exams.Include(e => e.Rules).Include(e => e.Questions).AsSplitQuery().FirstOrDefaultAsync(e => e.ExamId == examId, ct);

    public async Task<OperationResult> SubmitAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await LoadAsync(examId, ct);
        if (exam is null || !CanManage(exam, userId, isAdmin))
        {
            return NotFoundResult();
        }
        if (!IsEditable(exam.Status))
        {
            return OperationResult.Fail("Chỉ gửi duyệt được đề Nháp hoặc Bị từ chối.");
        }
        if (exam.QuestionCount == 0)
        {
            return OperationResult.Fail("Đề thi chưa có câu hỏi. Hãy soạn nội dung trước khi gửi duyệt.");
        }
        var check = await ValidateContentAsync(exam, ct);
        if (!check.Succeeded)
        {
            return OperationResult.Fail("Chưa thể gửi duyệt: " + check.Errors[0].Message);
        }

        var from = exam.Status;
        exam.Status = ExamStatus.PendingReview;
        exam.SubmittedAt = clock.GetUtcNow().UtcDateTime;
        exam.ReviewedById = null;
        exam.ReviewedAt = null;
        exam.RejectReason = null;
        Log(exam, ExamReviewAction.Submitted, from, userId);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamSubmitted, $"Exam #{exam.ExamId}", exam.Title);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> WithdrawAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await LoadAsync(examId, ct);
        if (exam is null || !CanManage(exam, userId, isAdmin))
        {
            return NotFoundResult();
        }
        if (exam.Status != ExamStatus.PendingReview)
        {
            return OperationResult.Fail("Chỉ rút lại được đề đang chờ duyệt.");
        }

        exam.Status = ExamStatus.Draft;
        Log(exam, ExamReviewAction.Withdrawn, ExamStatus.PendingReview, userId);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamWithdrawn, $"Exam #{exam.ExamId}", exam.Title);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> AssignReviewerAsync(int examId, string? reviewerId, string adminId, CancellationToken ct = default)
    {
        var exam = await LoadAsync(examId, ct);
        if (exam is null)
        {
            return NotFoundResult();
        }
        if (exam.Status is ExamStatus.Approved or ExamStatus.Published)
        {
            return OperationResult.Fail("Đề thi đã được duyệt, không cần giao người duyệt nữa.");
        }

        reviewerId = string.IsNullOrWhiteSpace(reviewerId) ? null : reviewerId;
        if (reviewerId is not null)
        {
            if (IsAuthor(exam, reviewerId))
            {
                return OperationResult.Fail("Không thể giao cho chính người tạo / soạn đề tự duyệt.");
            }
            if (!await IsActiveInstructorAsync(reviewerId))
            {
                return OperationResult.Fail("Người duyệt phải là giảng viên đang hoạt động.");
            }
        }

        exam.ReviewerId = reviewerId;
        Log(exam, ExamReviewAction.ReviewerAssigned, exam.Status, adminId, reviewerId,
            reviewerId is null ? "Bỏ giao người duyệt thay; quản trị viên tự duyệt." : null);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamReviewerAssigned, $"Exam #{exam.ExamId}", reviewerId ?? "(none)");
        return OperationResult.Ok();
    }

    public async Task<OperationResult> ApproveAsync(int examId, string? note, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await LoadAsync(examId, ct);
        if (exam is null)
        {
            return NotFoundResult();
        }
        if (ReviewBlockedReason(exam, userId, isAdmin) is { } blocked)
        {
            return OperationResult.Fail(blocked);
        }
        var check = await ValidateContentAsync(exam, ct);
        if (!check.Succeeded)
        {
            return OperationResult.Fail("Không thể duyệt: " + check.Errors[0].Message + " Hãy từ chối kèm lý do để người soạn sửa lại.");
        }

        exam.Status = ExamStatus.Approved;
        exam.ReviewedById = userId;
        exam.ReviewedAt = clock.GetUtcNow().UtcDateTime;
        exam.RejectReason = null;
        Log(exam, ExamReviewAction.Approved, ExamStatus.PendingReview, userId, note: note);
        if (!await SaveReviewDecisionAsync(exam, ExamStatus.Approved, ct))
        {
            return OperationResult.Fail(AlreadyReviewedMessage);
        }
        await audit.LogAsync(ExamAuditActions.ExamApproved, $"Exam #{exam.ExamId}", exam.Title);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> RejectAsync(int examId, string? reason, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await LoadAsync(examId, ct);
        if (exam is null)
        {
            return NotFoundResult();
        }
        if (ReviewBlockedReason(exam, userId, isAdmin) is { } blocked)
        {
            return OperationResult.Fail(blocked);
        }
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length < 5)
        {
            return OperationResult.Fail("Vui lòng ghi lý do từ chối (ít nhất 5 ký tự).");
        }
        if (reason.Length > 1000)
        {
            return OperationResult.Fail("Lý do từ chối tối đa 1000 ký tự.");
        }

        exam.Status = ExamStatus.Rejected;
        exam.ReviewedById = userId;
        exam.ReviewedAt = clock.GetUtcNow().UtcDateTime;
        exam.RejectReason = reason;
        Log(exam, ExamReviewAction.Rejected, ExamStatus.PendingReview, userId, note: reason);
        if (!await SaveReviewDecisionAsync(exam, ExamStatus.Rejected, ct))
        {
            return OperationResult.Fail(AlreadyReviewedMessage);
        }
        await audit.LogAsync(ExamAuditActions.ExamRejected, $"Exam #{exam.ExamId}", reason);
        return OperationResult.Ok();
    }

    private const string AlreadyReviewedMessage = "Đề này vừa được người khác duyệt hoặc từ chối. Hãy tải lại trang để xem trạng thái mới.";

    /// <summary>
    /// Saves a review decision only if the exam is still pending review. The status is claimed with a conditional
    /// UPDATE inside a transaction, so when two reviewers act at the same time only the first one is recorded.
    /// </summary>
    private async Task<bool> SaveReviewDecisionAsync(Exam exam, ExamStatus newStatus, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        var saved = await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var claimed = await db.Exams
                .Where(e => e.ExamId == exam.ExamId && e.Status == ExamStatus.PendingReview)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, newStatus), ct);
            if (claimed == 0)
            {
                await tx.RollbackAsync(ct);
                return false;
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return true;
        });
        if (!saved)
        {
            db.ChangeTracker.Clear();
        }
        return saved;
    }

    public async Task<OperationResult> PublishAsync(int examId, IReadOnlyCollection<int> classIds, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var adminId = userId;
        var exam = await db.Exams.Include(e => e.Rules).Include(e => e.Questions).Include(e => e.Classes).ThenInclude(c => c.Class)
            .AsSplitQuery().FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null || !CanManage(exam, userId, isAdmin))
        {
            return NotFoundResult();
        }
        if (exam.Status is not (ExamStatus.Approved or ExamStatus.Published))
        {
            return OperationResult.Fail("Chỉ phát hành được đề đã duyệt.");
        }

        var ids = (classIds ?? []).Distinct().ToList();
        if (ids.Count == 0)
        {
            return OperationResult.Fail("Hãy chọn ít nhất một lớp để phát hành đề.");
        }
        var classes = await db.Classes.AsNoTracking().Where(c => ids.Contains(c.ClassId))
            .Select(c => new { c.ClassId, c.Code, c.LockMode, c.EndDate, c.InstructorId }).ToListAsync(ct);
        if (classes.Count != ids.Count)
        {
            return OperationResult.Fail("Một số lớp đã chọn không tồn tại.");
        }
        if (!isAdmin && classes.FirstOrDefault(c => c.InstructorId != userId) is { } foreign)
        {
            return OperationResult.Fail($"Bạn chỉ phát hành được đề cho lớp mình phụ trách (lớp {foreign.Code} không phải lớp của bạn).");
        }
        var today = clock.GetLocalNow().Date;
        var locked = classes.FirstOrDefault(c => ClassLockRules.IsLocked(c.LockMode, c.EndDate, today)
                                                 && exam.Classes.All(ec => ec.ClassId != c.ClassId));
        if (locked is not null)
        {
            return OperationResult.Fail($"Lớp {locked.Code} đã khoá, không phát hành đề mới cho lớp này.");
        }

        var check = await ValidateContentAsync(exam, ct);
        if (!check.Succeeded)
        {
            return OperationResult.Fail("Không thể phát hành: " + check.Errors[0].Message);
        }

        // An instructor only changes their own classes; classes of other instructors stay on the exam.
        foreach (var old in exam.Classes.Where(c => !ids.Contains(c.ClassId) && (isAdmin || c.Class?.InstructorId == userId)).ToList())
        {
            exam.Classes.Remove(old);
        }
        foreach (var id in ids.Where(id => exam.Classes.All(c => c.ClassId != id)))
        {
            exam.Classes.Add(new ExamClass { ClassId = id, AssignedById = adminId, AssignedAt = clock.GetUtcNow().UtcDateTime });
        }

        var from = exam.Status;
        exam.Status = ExamStatus.Published;
        exam.IsPublished = true;
        exam.PublishedById = adminId;
        exam.PublishedAt = clock.GetUtcNow().UtcDateTime;
        var codes = string.Join(", ", classes.Select(c => c.Code).OrderBy(c => c));
        Log(exam, ExamReviewAction.Published, from, adminId, note: "Lớp: " + codes);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamPublished, $"Exam #{exam.ExamId}", codes);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UnpublishAsync(int examId, string adminId, CancellationToken ct = default)
    {
        var exam = await LoadAsync(examId, ct);
        if (exam is null)
        {
            return NotFoundResult();
        }
        if (exam.Status != ExamStatus.Published)
        {
            return OperationResult.Fail("Đề thi chưa được phát hành.");
        }

        // Back to "Đã duyệt": attempts and class assignments are kept, learners simply cannot start it any more.
        exam.Status = ExamStatus.Approved;
        exam.IsPublished = false;
        Log(exam, ExamReviewAction.Unpublished, ExamStatus.Published, adminId);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamUnpublished, $"Exam #{exam.ExamId}", exam.Title);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> ReopenAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await LoadAsync(examId, ct);
        if (exam is null || !CanManage(exam, userId, isAdmin))
        {
            return NotFoundResult();
        }
        if (exam.Status != ExamStatus.Approved)
        {
            return OperationResult.Fail("Chỉ mở lại được đề đã duyệt và chưa phát hành (hãy gỡ phát hành trước).");
        }

        exam.Status = ExamStatus.Draft;
        exam.ReviewedById = null;
        exam.ReviewedAt = null;
        Log(exam, ExamReviewAction.Reopened, ExamStatus.Approved, userId, note: "Sửa xong phải gửi duyệt lại.");
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamReopened, $"Exam #{exam.ExamId}", exam.Title);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null)
        {
            return NotFoundResult();
        }
        if (!IsEditable(exam.Status))
        {
            return OperationResult.Fail("Chỉ xoá được đề Nháp hoặc Bị từ chối.");
        }
        if (await db.ExamAttempts.AnyAsync(a => a.ExamId == examId, ct))
        {
            return OperationResult.Fail("Đề thi đã có lượt làm bài nên không xoá được, để giữ kết quả của học viên.");
        }

        FileUploadHelper.DeleteFile(exam.AttachmentPath, FileUploadHelper.PrivateRoot(env));
        db.Exams.Remove(exam);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ExamAuditActions.ExamDeleted, $"Exam #{examId}", exam.Title);
        return OperationResult.Ok();
    }

    public async Task<(string Path, string Name)?> GetAttachmentAsync(int examId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var file = await Visible(userId, isAdmin).AsNoTracking()
            .Where(e => e.ExamId == examId && e.AttachmentPath != null)
            .Select(e => new { e.AttachmentPath, e.AttachmentName })
            .FirstOrDefaultAsync(ct);
        return file is null ? null : (file.AttachmentPath!, file.AttachmentName ?? "de-thi");
    }

    // ------------------------------------------------------------------ results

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

        var rows = FilterAttempts(examId, filter).OrderByDescending(a => a.StartedAt).Select(a => new AttemptRow(a.AttemptId, a.ExamId, a.Exam!.Title,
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

    public async Task<(string FileName, byte[] Content)?> ExportAttemptsAsync(int examId, AttemptListFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var exam = await Manageable(userId, isAdmin).AsNoTracking().Select(e => new { e.ExamId, e.Title }).FirstOrDefaultAsync(e => e.ExamId == examId, ct);
        if (exam is null) return null;
        var rows = await FilterAttempts(examId, filter).OrderByDescending(a => a.StartedAt)
            .Select(a => new { a.Learner!.FullName, a.Learner.UserName, a.StartedAt, a.SubmittedAt, a.Status, a.CorrectCount, a.TotalQuestions, a.Score, a.PassScore, a.IsPassed, a.TabSwitchCount })
            .ToListAsync(ct);
        return ($"ket-qua-de-{examId}.xlsx", ExcelTables.Build(new ExcelTables.Sheet("Kết quả",
            ["Đề thi", "Học viên", "Tên đăng nhập", "Bắt đầu", "Nộp bài", "Phút làm bài", "Trạng thái", "Số câu đúng", "Tổng số câu", "Điểm (%)", "Điểm đạt (%)", "Kết quả", "Rời tab"],
            rows.Select(a => new object?[]
            {
                exam.Title, a.FullName, a.UserName, a.StartedAt.ToLocalTime(), a.SubmittedAt?.ToLocalTime(),
                a.SubmittedAt is { } end ? Math.Round((end - a.StartedAt).TotalMinutes, 1) : null, ExamDisplay.StatusText(a.Status),
                a.CorrectCount, a.TotalQuestions, a.Score, a.PassScore, a.IsPassed switch { true => "Đạt", false => "Không đạt", _ => "" }, a.TabSwitchCount
            }))));
    }

    private IQueryable<ExamAttempt> FilterAttempts(int examId, AttemptListFilter filter)
    {
        var query = db.ExamAttempts.AsNoTracking().Where(a => a.ExamId == examId);
        if (filter.Status is { } status)
        {
            query = query.Where(a => a.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(a => a.Learner!.FullName.Contains(s) || a.Learner.UserName!.Contains(s) || a.Learner.Email!.Contains(s));
        }
        return query;
    }

    public async Task<AttemptReviewViewModel?> GetAttemptReviewAsync(int attemptId, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var allowed = await db.ExamAttempts.AsNoTracking()
            .AnyAsync(a => a.AttemptId == attemptId && (isAdmin || a.Exam!.CreatedById == userId || a.Exam.AssignedToId == userId), ct);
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
