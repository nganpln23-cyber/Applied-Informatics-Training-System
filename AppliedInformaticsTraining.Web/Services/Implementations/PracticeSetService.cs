using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.PracticeSets;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public static class PracticeAuditActions
{
    public const string SetCreated = "Practice set created";
    public const string SetUpdated = "Practice set updated";
    public const string SetDeleted = "Practice set deleted";
    public const string SetAssigned = "Practice set assigned";
    public const string AssignmentRemoved = "Practice assignment removed";
}

/// <summary>Practical bank browsing and practice sets ("Đề luyện tập") assigned to classes (B3, B4, B6).</summary>
public class PracticeSetService(ApplicationDbContext db, IAuditService audit, TimeProvider clock) : IPracticeSetService
{
    private const int PageSize = 15;

    private IQueryable<PracticalExercise> ActiveBank() =>
        db.PracticalExercises.AsNoTracking().Where(e => e.Topic!.IsActive && e.Topic.Module!.IsActive);

    private static IQueryable<BankExerciseItem> ProjectBank(IQueryable<PracticalExercise> q) =>
        q.Select(e => new BankExerciseItem(e.Id, e.Title, e.OfficeApp, e.TopicId, e.Topic!.Module!.Name + " / " + e.Topic.Name,
            e.MaxScore, e.Checklists.Count, e.SolutionNote != null || e.SampleResultFilePath != null, e.Description));

    // ------------------------------------------------------------------ bank

    public async Task<BankIndexViewModel> GetBankAsync(BankFilter filter, CancellationToken ct = default)
    {
        var query = ActiveBank();
        if (filter.App is { } app) query = query.Where(e => e.OfficeApp == app);
        if (filter.TopicId is { } topic) query = query.Where(e => e.TopicId == topic);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(e => e.Title.Contains(s) || e.Description.Contains(s));
        }

        var counts = await ActiveBank().GroupBy(e => e.OfficeApp).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var topics = await db.Topics.AsNoTracking().Where(t => t.IsActive && t.Module!.IsActive)
            .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder)
            .Select(t => new SelectListItem(t.Module!.Name + " / " + t.Name, t.TopicId.ToString())).ToListAsync(ct);

        return new BankIndexViewModel
        {
            Filter = filter,
            Items = await PaginatedList<BankExerciseItem>.CreateAsync(ProjectBank(query.OrderBy(e => e.OfficeApp).ThenBy(e => e.Id)),
                filter.Page, 20),
            Counts = counts,
            Topics = topics
        };
    }

    // ------------------------------------------------------------------ sets

    private static bool CanEdit(PracticeSet set, string userId, bool isAdmin) => isAdmin || set.CreatedById == userId;

    public async Task<PaginatedList<PracticeSetListItem>> SearchAsync(PracticeSetFilter filter, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var query = db.PracticeSets.AsNoTracking();
        if (!isAdmin && filter.Scope != "all") query = query.Where(s => s.CreatedById == userId);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(x => x.Title.Contains(s));
        }
        var projected = query.OrderByDescending(s => s.CreatedAt).Select(s => new PracticeSetListItem(s.Id, s.Title, s.Items.Count,
            s.Assignments.Count, s.CreatedBy!.FullName, s.CreatedAt, isAdmin || s.CreatedById == userId));
        return await PaginatedList<PracticeSetListItem>.CreateAsync(projected, filter.Page, PageSize);
    }

    public async Task<PracticeSetFormViewModel> NewFormAsync(CancellationToken ct = default)
    {
        var form = new PracticeSetFormViewModel();
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task<PracticeSetFormViewModel?> GetFormAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var set = await db.PracticeSets.AsNoTracking().Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == id, ct);
        if (set is null || !CanEdit(set, userId, isAdmin)) return null;
        var form = new PracticeSetFormViewModel
        {
            Id = set.Id,
            Title = set.Title,
            Description = set.Description,
            ExerciseIds = set.Items.OrderBy(i => i.DisplayOrder).Select(i => i.PracticalExerciseId).ToList()
        };
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task FillLookupsAsync(PracticeSetFormViewModel form, CancellationToken ct = default)
    {
        form.ExerciseIds ??= [];
        form.Bank = await ProjectBank(ActiveBank().OrderBy(e => e.OfficeApp).ThenBy(e => e.TopicId).ThenBy(e => e.Id)).ToListAsync(ct);
    }

    private async Task<OperationResult> ValidateAsync(PracticeSetFormViewModel form, CancellationToken ct)
    {
        form.ExerciseIds = (form.ExerciseIds ?? []).Distinct().ToList();
        if (form.ExerciseIds.Count == 0) return OperationResult.Fail(nameof(form.ExerciseIds), "Hãy chọn ít nhất một bài thực hành.");
        if (form.ExerciseIds.Count > 50) return OperationResult.Fail(nameof(form.ExerciseIds), "Một đề luyện tập có tối đa 50 bài.");
        var found = await ActiveBank().CountAsync(e => form.ExerciseIds.Contains(e.Id), ct);
        return found == form.ExerciseIds.Count
            ? OperationResult.Ok()
            : OperationResult.Fail(nameof(form.ExerciseIds), "Một số bài đã chọn không còn trong ngân hàng (hoặc chủ đề đã ngừng hoạt động).");
    }

    private static void ApplyItems(PracticeSet set, PracticeSetFormViewModel form)
    {
        set.Title = form.Title.Trim();
        set.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
        var order = 1;
        foreach (var id in form.ExerciseIds)
        {
            set.Items.Add(new PracticeSetItem { PracticalExerciseId = id, DisplayOrder = order++ });
        }
    }

    public async Task<(OperationResult Result, int Id)> CreateAsync(PracticeSetFormViewModel form, string userId, CancellationToken ct = default)
    {
        var valid = await ValidateAsync(form, ct);
        if (!valid.Succeeded) return (valid, 0);
        var set = new PracticeSet { CreatedById = userId };
        ApplyItems(set, form);
        db.PracticeSets.Add(set);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(PracticeAuditActions.SetCreated, $"PracticeSet #{set.Id}", set.Title);
        return (OperationResult.Ok(), set.Id);
    }

    public async Task<OperationResult> UpdateAsync(int id, PracticeSetFormViewModel form, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var set = await db.PracticeSets.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == id, ct);
        if (set is null || !CanEdit(set, userId, isAdmin)) return OperationResult.Fail("Không tìm thấy đề luyện tập hoặc bạn không có quyền sửa.");
        var valid = await ValidateAsync(form, ct);
        if (!valid.Succeeded) return valid;

        // Learners' submissions belong to the exercises, so changing the list never deletes any work.
        db.PracticeSetItems.RemoveRange(set.Items);
        set.Items.Clear();
        ApplyItems(set, form);
        set.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(PracticeAuditActions.SetUpdated, $"PracticeSet #{set.Id}", set.Title);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var set = await db.PracticeSets.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (set is null || !CanEdit(set, userId, isAdmin)) return OperationResult.Fail("Không tìm thấy đề luyện tập hoặc bạn không có quyền xoá.");
        if (await db.PracticeAssignments.AnyAsync(a => a.PracticeSetId == id, ct))
            return OperationResult.Fail("Đề luyện tập đang được giao cho lớp. Hãy gỡ khỏi các lớp trước khi xoá.");
        db.PracticeSets.Remove(set);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(PracticeAuditActions.SetDeleted, $"PracticeSet #{id}", set.Title);
        return OperationResult.Ok();
    }

    public async Task<PracticeSetDetailsViewModel?> GetDetailsAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var set = await db.PracticeSets.AsNoTracking().Include(s => s.CreatedBy).FirstOrDefaultAsync(s => s.Id == id, ct);
        if (set is null) return null;

        var items = await ProjectBank(db.PracticeSetItems.AsNoTracking().Where(i => i.PracticeSetId == id)
            .OrderBy(i => i.DisplayOrder).Select(i => i.PracticalExercise!)).ToListAsync(ct);
        var exerciseIds = items.Select(i => i.Id).ToList();
        var today = clock.GetLocalNow().Date;

        var rows = await db.PracticeAssignments.AsNoTracking().Where(a => a.PracticeSetId == id)
            .OrderBy(a => a.OpenAt)
            .Select(a => new
            {
                a.Id, a.ClassId, a.Class!.Code, a.Class.Name, a.OpenAt, a.DueAt, a.SolutionMode, a.SolutionOpenAt,
                a.Class.InstructorId, a.Class.LockMode, a.Class.EndDate,
                Learners = a.Class.Enrollments.Where(e => !e.IsDeleted).Select(e => e.LearnerId).ToList()
            }).ToListAsync(ct);

        var learnerIds = rows.SelectMany(r => r.Learners).Distinct().ToList();
        var subs = await db.PracticalSubmissions.AsNoTracking()
            .Where(s => exerciseIds.Contains(s.PracticalExerciseId) && learnerIds.Contains(s.LearnerId))
            .Select(s => new { s.LearnerId, s.Status }).ToListAsync(ct);

        var assignments = rows.Select(r =>
        {
            var mine = subs.Where(s => r.Learners.Contains(s.LearnerId)).ToList();
            return new PracticeAssignmentRow(r.Id, r.ClassId, r.Code, r.Name, r.OpenAt, r.DueAt, r.SolutionMode, r.SolutionOpenAt,
                r.Learners.Count, mine.Count, mine.Count(s => s.Status == SubmissionStatus.Graded),
                ClassLockRules.IsLocked(r.LockMode, r.EndDate, today), isAdmin || r.InstructorId == userId);
        }).ToList();

        var classQuery = db.Classes.AsNoTracking().Where(c => isAdmin || c.InstructorId == userId);
        var classOptions = (await classQuery.OrderByDescending(c => c.StartDate)
                .Select(c => new { c.ClassId, c.Code, c.Name, c.LockMode, c.EndDate }).ToListAsync(ct))
            .Where(c => !ClassLockRules.IsLocked(c.LockMode, c.EndDate, today))
            .Select(c => new SelectListItem($"{c.Code} – {c.Name}", c.ClassId.ToString()))
            .ToList();

        return new PracticeSetDetailsViewModel
        {
            Id = set.Id,
            Title = set.Title,
            Description = set.Description,
            CreatedBy = set.CreatedBy?.FullName ?? "",
            CreatedAt = set.CreatedAt,
            CanEdit = CanEdit(set, userId, isAdmin),
            IsAdmin = isAdmin,
            Items = items,
            Assignments = assignments,
            ClassOptions = classOptions
        };
    }

    // ------------------------------------------------------------------ assignments

    public async Task<OperationResult> AssignAsync(int setId, PracticeAssignInput input, string userId, bool isAdmin, CancellationToken ct = default)
    {
        if (!await db.PracticeSets.AnyAsync(s => s.Id == setId && s.Items.Any(), ct))
            return OperationResult.Fail("Không tìm thấy đề luyện tập, hoặc đề chưa có bài nào.");

        var cls = await db.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.ClassId == input.ClassId, ct);
        if (cls is null || (!isAdmin && cls.InstructorId != userId))
            return OperationResult.Fail(nameof(input.ClassId), "Bạn chỉ giao đề cho lớp mình phụ trách.");
        if (cls.IsLockedOn(clock.GetLocalNow().Date))
            return OperationResult.Fail(nameof(input.ClassId), $"Lớp {cls.Code} đã khoá, không giao đề mới.");
        if (input.DueAt is { } due && due <= input.OpenAt)
            return OperationResult.Fail(nameof(input.DueAt), "Hạn nộp phải sau thời điểm mở đề.");
        if (input.SolutionMode == SolutionOpenMode.FromDate && input.SolutionOpenAt is null)
            return OperationResult.Fail(nameof(input.SolutionOpenAt), "Hãy chọn ngày mở đáp án.");
        if (input.SolutionMode == SolutionOpenMode.AfterDue && input.DueAt is null)
            return OperationResult.Fail(nameof(input.DueAt), "Chế độ \"Sau hạn nộp\" cần có hạn nộp.");

        var assignment = await db.PracticeAssignments.FirstOrDefaultAsync(a => a.PracticeSetId == setId && a.ClassId == input.ClassId, ct);
        var isNew = assignment is null;
        assignment ??= new PracticeAssignment { PracticeSetId = setId, ClassId = input.ClassId, AssignedById = userId };
        assignment.OpenAt = input.OpenAt;
        assignment.DueAt = input.DueAt;
        assignment.SolutionMode = input.SolutionMode;
        assignment.SolutionOpenAt = input.SolutionMode == SolutionOpenMode.FromDate ? input.SolutionOpenAt : null;
        if (isNew) db.PracticeAssignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(PracticeAuditActions.SetAssigned, $"PracticeSet #{setId}",
            $"{cls.Code}: mở {input.OpenAt:dd/MM/yyyy HH:mm}, hạn {input.DueAt?.ToString("dd/MM/yyyy HH:mm") ?? "không"}, đáp án {input.SolutionMode.ToDisplay()}");
        return OperationResult.Ok();
    }

    public async Task<OperationResult> RemoveAssignmentAsync(int assignmentId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var a = await db.PracticeAssignments.Include(x => x.Class).FirstOrDefaultAsync(x => x.Id == assignmentId, ct);
        if (a is null || (!isAdmin && a.Class!.InstructorId != userId))
            return OperationResult.Fail("Không tìm thấy lượt giao đề hoặc bạn không có quyền.");
        db.PracticeAssignments.Remove(a);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(PracticeAuditActions.AssignmentRemoved, $"PracticeSet #{a.PracticeSetId}", a.Class!.Code);
        return OperationResult.Ok();
    }

    public async Task<AssignmentProgressViewModel?> GetProgressAsync(int assignmentId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var a = await db.PracticeAssignments.AsNoTracking()
            .Include(x => x.PracticeSet!).ThenInclude(s => s.Items).ThenInclude(i => i.PracticalExercise)
            .Include(x => x.Class)
            .FirstOrDefaultAsync(x => x.Id == assignmentId, ct);
        if (a is null || (!isAdmin && a.Class!.InstructorId != userId)) return null;

        var exercises = a.PracticeSet!.Items.OrderBy(i => i.DisplayOrder)
            .Select(i => (i.PracticalExerciseId, i.PracticalExercise!.Title, i.PracticalExercise.MaxScore)).ToList();
        var exerciseIds = exercises.Select(e => e.PracticalExerciseId).ToList();
        var learners = await db.ClassEnrollments.AsNoTracking().Where(e => e.ClassId == a.ClassId && !e.IsDeleted)
            .OrderBy(e => e.Learner!.FullName)
            .Select(e => new { e.LearnerId, e.Learner!.FullName, e.Learner.UserName }).ToListAsync(ct);
        var ids = learners.Select(l => l.LearnerId).ToList();
        var subs = await db.PracticalSubmissions.AsNoTracking()
            .Where(s => exerciseIds.Contains(s.PracticalExerciseId) && ids.Contains(s.LearnerId))
            .ToListAsync(ct);

        return new AssignmentProgressViewModel
        {
            AssignmentId = a.Id,
            PracticeSetId = a.PracticeSetId,
            SetTitle = a.PracticeSet.Title,
            ClassCode = a.Class!.Code,
            OpenAt = a.OpenAt,
            DueAt = a.DueAt,
            Exercises = exercises.Select(e => (e.PracticalExerciseId, e.Title, e.MaxScore)).ToList(),
            Rows = learners.Select(l => new LearnerProgressRow(l.FullName, l.UserName ?? "", exercises.Select(e =>
            {
                var s = subs.FirstOrDefault(x => x.LearnerId == l.LearnerId && x.PracticalExerciseId == e.PracticalExerciseId);
                var submittedLocal = s?.SubmittedAt.ToLocalTime();
                return new ProgressCell(e.PracticalExerciseId, s?.Id, s?.Status, s?.TotalScore, e.MaxScore, s?.SubmittedAt,
                    a.DueAt is { } due && submittedLocal > due);
            }).ToList())).ToList()
        };
    }
}

/// <summary>Learner side of practice sets: what is visible, what can be submitted, when the solution opens.</summary>
public class PracticalAccessService(ApplicationDbContext db, TimeProvider clock) : IPracticalAccessService
{
    private record AccessRow(DateTime OpenAt, DateTime? DueAt, SolutionOpenMode SolutionMode, DateTime? SolutionOpenAt,
        ClassLockMode LockMode, DateTime EndDate, bool EnrollmentLocked);

    /// <summary>Assignments of the classes the learner is enrolled in (removed enrollments excluded).</summary>
    private IQueryable<PracticeAssignment> LearnerAssignments(string learnerId) =>
        db.PracticeAssignments.AsNoTracking()
            .Where(a => a.Class!.Enrollments.Any(e => e.LearnerId == learnerId && !e.IsDeleted));

    public async Task<IReadOnlyList<LearnerAssignmentViewModel>> GetLearnerAssignmentsAsync(string learnerId, CancellationToken ct = default)
    {
        var rows = await LearnerAssignments(learnerId)
            .OrderByDescending(a => a.OpenAt)
            .Select(a => new
            {
                a.Id, a.OpenAt, a.DueAt, a.SolutionMode, a.SolutionOpenAt, a.PracticeSet!.Title, a.PracticeSet.Description,
                a.Class!.Code, a.Class.LockMode, a.Class.EndDate,
                EnrollmentLocked = a.Class.Enrollments.Any(e => e.LearnerId == learnerId && !e.IsDeleted && e.IsLocked),
                Items = a.PracticeSet.Items.OrderBy(i => i.DisplayOrder).Select(i => new
                {
                    i.PracticalExerciseId, i.PracticalExercise!.Title, i.PracticalExercise.OfficeApp,
                    Topic = i.PracticalExercise.Topic!.Name, i.PracticalExercise.MaxScore
                }).ToList()
            }).ToListAsync(ct);

        var exerciseIds = rows.SelectMany(r => r.Items.Select(i => i.PracticalExerciseId)).Distinct().ToList();
        var subs = await db.PracticalSubmissions.AsNoTracking()
            .Where(s => s.LearnerId == learnerId && exerciseIds.Contains(s.PracticalExerciseId))
            .ToDictionaryAsync(s => s.PracticalExerciseId, ct);
        var now = clock.GetLocalNow().DateTime;
        var today = clock.GetLocalNow().Date;

        return rows.Select(r =>
        {
            var classLocked = ClassLockRules.IsLocked(r.LockMode, r.EndDate, today);
            return new LearnerAssignmentViewModel
            {
                AssignmentId = r.Id,
                SetTitle = r.Title,
                Description = r.Description,
                ClassCode = r.Code,
                OpenAt = r.OpenAt,
                DueAt = r.DueAt,
                IsOpen = r.OpenAt <= now,
                IsPastDue = r.DueAt is { } d && now > d,
                IsReadOnly = classLocked || r.EnrollmentLocked,
                ReadOnlyReason = classLocked ? "Lớp đã khoá." : r.EnrollmentLocked ? "Bạn đang bị khoá trong lớp này." : null,
                SolutionMode = r.SolutionMode,
                SolutionOpenAt = r.SolutionOpenAt,
                Exercises = r.Items.Select(i =>
                {
                    subs.TryGetValue(i.PracticalExerciseId, out var s);
                    return new LearnerExerciseItem(i.PracticalExerciseId, i.Title, i.OfficeApp, i.Topic, i.MaxScore, s?.Status, s?.TotalScore);
                }).ToList()
            };
        }).ToList();
    }

    public async Task<ExerciseAccess> GetExerciseAccessAsync(int exerciseId, string learnerId, CancellationToken ct = default)
    {
        var rows = await LearnerAssignments(learnerId)
            .Where(a => a.PracticeSet!.Items.Any(i => i.PracticalExerciseId == exerciseId))
            .Select(a => new AccessRow(a.OpenAt, a.DueAt, a.SolutionMode, a.SolutionOpenAt, a.Class!.LockMode, a.Class.EndDate,
                a.Class.Enrollments.Any(e => e.LearnerId == learnerId && !e.IsDeleted && e.IsLocked)))
            .ToListAsync(ct);
        if (rows.Count == 0) return ExerciseAccess.None;

        var now = clock.GetLocalNow().DateTime;
        var today = clock.GetLocalNow().Date;
        var open = rows.Where(r => r.OpenAt <= now).ToList();
        if (open.Count == 0)
        {
            var first = rows.Min(r => r.OpenAt);
            return new ExerciseAccess(false, false, $"Đề mở lúc {first:dd/MM/yyyy HH:mm}.", false, null, null);
        }

        var graded = await db.PracticalSubmissions.AnyAsync(s => s.PracticalExerciseId == exerciseId && s.LearnerId == learnerId
                                                                 && s.Status == SubmissionStatus.Graded, ct);

        // Submitting: any open, writable assignment that is not past its deadline.
        var writable = open.Where(r => !ClassLockRules.IsLocked(r.LockMode, r.EndDate, today) && !r.EnrollmentLocked).ToList();
        var canSubmit = writable.Any(r => r.DueAt is null || now <= r.DueAt);
        string? blocked = null;
        if (!canSubmit)
        {
            blocked = writable.Count == 0
                ? "Lớp đã khoá hoặc bạn đang bị khoá: chỉ xem được, không nộp bài mới."
                : $"Đã quá hạn nộp ({writable.Max(r => r.DueAt):dd/MM/yyyy HH:mm}).";
        }

        // Reference solution: any open assignment whose rule is met.
        bool Opens(AccessRow r) => r.SolutionMode switch
        {
            SolutionOpenMode.Immediately => true,
            SolutionOpenMode.AfterDue => r.DueAt is DateTime d && now > d,
            SolutionOpenMode.AfterGraded => graded,
            SolutionOpenMode.FromDate => r.SolutionOpenAt is DateTime f && now >= f,
            _ => false
        };
        var canSee = open.Any(r => Opens(r));
        string? hint = null;
        if (!canSee)
        {
            var r = open[0];
            hint = r.SolutionMode switch
            {
                SolutionOpenMode.AfterDue => $"Đáp án tham khảo mở sau hạn nộp {r.DueAt:dd/MM/yyyy HH:mm}.",
                SolutionOpenMode.AfterGraded => "Đáp án tham khảo mở sau khi bài của bạn được chấm.",
                SolutionOpenMode.FromDate => $"Đáp án tham khảo mở từ {r.SolutionOpenAt:dd/MM/yyyy HH:mm}.",
                _ => "Giảng viên không mở đáp án tham khảo cho bài này."
            };
        }

        var dueShown = writable.Where(r => r.DueAt is not null).Select(r => r.DueAt).DefaultIfEmpty(null).Max();
        return new ExerciseAccess(true, canSubmit, blocked, canSee, hint, dueShown);
    }

    public Task<bool> CanGradeAsync(int exerciseId, string learnerId, string instructorId, CancellationToken ct = default) =>
        db.PracticalExercises.AnyAsync(e => e.Id == exerciseId && (e.CreatedById == instructorId
            || db.PracticeAssignments.Any(a => a.Class!.InstructorId == instructorId
                                               && a.PracticeSet!.Items.Any(i => i.PracticalExerciseId == exerciseId)
                                               && a.Class.Enrollments.Any(en => en.LearnerId == learnerId && !en.IsDeleted))), ct);
}
