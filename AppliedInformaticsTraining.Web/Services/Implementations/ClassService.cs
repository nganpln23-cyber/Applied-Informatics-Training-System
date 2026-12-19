using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Classes;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class ClassService(ApplicationDbContext db, UserManager<ApplicationUser> users, IAuditService audit, TimeProvider clock) : IClassService
{
    private DateTime Today => clock.GetLocalNow().Date;

    // ------------------------------------------------------------------ list / form

    public async Task<PaginatedList<ClassListItemViewModel>> SearchAsync(ClassFilter filter, string userId, bool isAdmin,
        int pageSize = 15, CancellationToken ct = default)
    {
        var today = Today;
        var query = db.Classes.AsNoTracking();
        if (!isAdmin) query = query.Where(c => c.InstructorId == userId);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(c => c.Code.Contains(s) || c.Name.Contains(s) || c.Instructor!.FullName.Contains(s));
        }
        if (filter.ModuleId is { } moduleId) query = query.Where(c => c.ModuleId == moduleId);
        if (filter.Status == "locked")
            query = query.Where(c => c.LockMode == ClassLockMode.Locked || (c.LockMode == ClassLockMode.Auto && c.EndDate < today));
        else if (filter.Status == "open")
            query = query.Where(c => !(c.LockMode == ClassLockMode.Locked || (c.LockMode == ClassLockMode.Auto && c.EndDate < today)));

        var rows = query.OrderByDescending(c => c.StartDate).ThenBy(c => c.Code).Select(c => new ClassListItemViewModel
        {
            ClassId = c.ClassId,
            Code = c.Code,
            Name = c.Name,
            ModuleName = c.Module!.Name,
            InstructorName = c.Instructor!.FullName,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            LearnerCount = c.Enrollments.Count(e => !e.IsDeleted),
            LockMode = c.LockMode,
            IsLocked = c.LockMode == ClassLockMode.Locked || (c.LockMode == ClassLockMode.Auto && c.EndDate < today),
            PendingRemovalRequests = db.EnrollmentRemovalRequests.Count(r =>
                r.Enrollment!.ClassId == c.ClassId && r.Status == RequestStatus.Pending)
        });
        return await PaginatedList<ClassListItemViewModel>.CreateAsync(rows, filter.Page, pageSize);
    }

    public async Task<ClassFormViewModel> NewFormAsync(CancellationToken ct = default)
    {
        var form = new ClassFormViewModel();
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task FillLookupsAsync(ClassFormViewModel form, CancellationToken ct = default)
    {
        form.Modules = await db.Modules.AsNoTracking()
            .Where(m => m.IsActive || m.ModuleId == form.ModuleId)
            .OrderBy(m => m.Name)
            .Select(m => new SelectListItem(m.Name, m.ModuleId.ToString()))
            .ToListAsync(ct);
        var instructors = await users.GetUsersInRoleAsync(AppRoles.Instructor);
        form.Instructors = instructors
            .Where(u => u.IsActive || u.Id == form.InstructorId)
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem($"{u.FullName} ({u.UserName})", u.Id))
            .ToList();
    }

    public async Task<ClassFormViewModel?> GetFormAsync(int classId, CancellationToken ct = default)
    {
        var c = await db.Classes.AsNoTracking().Include(x => x.Sessions).FirstOrDefaultAsync(x => x.ClassId == classId, ct);
        if (c is null) return null;
        var first = c.Sessions.OrderBy(s => s.SessionNumber).FirstOrDefault();
        var form = new ClassFormViewModel
        {
            ClassId = c.ClassId,
            Code = c.Code,
            Name = c.Name,
            ModuleId = c.ModuleId,
            InstructorId = c.InstructorId,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            SessionCount = c.SessionCount,
            StudyDays = ParseDays(c.StudyDays),
            StartTime = first?.StartTime ?? new TimeOnly(7, 30),
            EndTime = first?.EndTime ?? new TimeOnly(10, 30),
            Room = first?.Room
        };
        await FillLookupsAsync(form, ct);
        return form;
    }

    // ------------------------------------------------------------------ create / update

    public async Task<(OperationResult Result, int ClassId)> CreateAsync(ClassFormViewModel form, string adminId, CancellationToken ct = default)
    {
        var check = await ValidateFormAsync(form, ct);
        if (!check.Succeeded) return (check, 0);

        var schedule = BuildSchedule(form.StartDate, form.EndDate, form.SessionCount, form.StudyDays);
        if (schedule.Count < form.SessionCount) return (ScheduleError(form, schedule.Count), 0);

        var entity = new CourseClass
        {
            Code = form.Code.Trim().ToUpperInvariant(),
            Name = form.Name.Trim(),
            ModuleId = form.ModuleId,
            InstructorId = form.InstructorId,
            StartDate = form.StartDate.Date,
            EndDate = form.EndDate.Date,
            SessionCount = form.SessionCount,
            StudyDays = FormatDays(form.StudyDays),
            CreatedById = adminId
        };
        AddSessions(entity, schedule, form);
        db.Classes.Add(entity);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ClassAuditActions.ClassCreated, $"Class #{entity.ClassId} {entity.Code}",
            $"{entity.StartDate:dd/MM/yyyy}-{entity.EndDate:dd/MM/yyyy}, {entity.SessionCount} sessions");
        return (OperationResult.Ok(), entity.ClassId);
    }

    public async Task<OperationResult> UpdateAsync(ClassFormViewModel form, string adminId, CancellationToken ct = default)
    {
        var entity = await db.Classes.Include(c => c.Sessions).FirstOrDefaultAsync(c => c.ClassId == form.ClassId, ct);
        if (entity is null) return OperationResult.Fail("Không tìm thấy lớp học.");

        var check = await ValidateFormAsync(form, ct);
        if (!check.Succeeded) return check;

        var scheduleChanged = entity.StartDate != form.StartDate.Date || entity.EndDate != form.EndDate.Date
                              || entity.SessionCount != form.SessionCount || entity.StudyDays != FormatDays(form.StudyDays);
        if (scheduleChanged && !form.RegenerateSessions && entity.SessionCount != form.SessionCount)
        {
            return OperationResult.Fail(nameof(form.RegenerateSessions),
                "Đổi số buổi thì phải chọn \"Tạo lại thời khoá biểu\".");
        }

        if (form.RegenerateSessions)
        {
            var schedule = BuildSchedule(form.StartDate, form.EndDate, form.SessionCount, form.StudyDays);
            if (schedule.Count < form.SessionCount) return ScheduleError(form, schedule.Count);
            db.ClassSessions.RemoveRange(entity.Sessions);
            entity.Sessions.Clear();
            AddSessions(entity, schedule, form);
        }

        entity.Code = form.Code.Trim().ToUpperInvariant();
        entity.Name = form.Name.Trim();
        entity.ModuleId = form.ModuleId;
        entity.InstructorId = form.InstructorId;
        entity.StartDate = form.StartDate.Date;
        entity.EndDate = form.EndDate.Date;
        entity.SessionCount = form.SessionCount;
        entity.StudyDays = FormatDays(form.StudyDays);
        entity.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ClassAuditActions.ClassUpdated, $"Class #{entity.ClassId} {entity.Code}",
            form.RegenerateSessions ? "Timetable regenerated" : null);
        return OperationResult.Ok();
    }

    private async Task<OperationResult> ValidateFormAsync(ClassFormViewModel form, CancellationToken ct)
    {
        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Classes.AnyAsync(c => c.Code == code && c.ClassId != form.ClassId, ct))
            return OperationResult.Fail(nameof(form.Code), "Mã lớp đã tồn tại.");
        if (!await db.Modules.AnyAsync(m => m.ModuleId == form.ModuleId, ct))
            return OperationResult.Fail(nameof(form.ModuleId), "Môn học không tồn tại.");
        var instructor = await users.FindByIdAsync(form.InstructorId);
        if (instructor is null || !await users.IsInRoleAsync(instructor, AppRoles.Instructor))
            return OperationResult.Fail(nameof(form.InstructorId), "Người phụ trách phải là tài khoản giảng viên.");
        return OperationResult.Ok();
    }

    /// <summary>Dates of the sessions: the chosen weekdays from the start date, at most <paramref name="count"/>, not after the end date.</summary>
    internal static List<DateTime> BuildSchedule(DateTime start, DateTime end, int count, IReadOnlyCollection<DayOfWeek> days)
    {
        var result = new List<DateTime>();
        for (var d = start.Date; d <= end.Date && result.Count < count; d = d.AddDays(1))
        {
            if (days.Contains(d.DayOfWeek)) result.Add(d);
        }
        return result;
    }

    private static OperationResult ScheduleError(ClassFormViewModel form, int available) =>
        OperationResult.Fail(nameof(form.EndDate),
            $"Từ {form.StartDate:dd/MM/yyyy} đến {form.EndDate:dd/MM/yyyy} với các thứ đã chọn chỉ xếp được {available} buổi, " +
            $"cần {form.SessionCount} buổi. Hãy lùi ngày kết thúc, chọn thêm thứ học hoặc giảm số buổi.");

    private static void AddSessions(CourseClass entity, List<DateTime> schedule, ClassFormViewModel form)
    {
        for (var i = 0; i < schedule.Count; i++)
        {
            entity.Sessions.Add(new ClassSession
            {
                SessionNumber = i + 1,
                Date = schedule[i],
                StartTime = form.StartTime,
                EndTime = form.EndTime,
                Room = string.IsNullOrWhiteSpace(form.Room) ? null : form.Room.Trim(),
                Content = $"Buổi {i + 1}"
            });
        }
    }

    internal static List<DayOfWeek> ParseDays(string? value) =>
        (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => int.TryParse(v, out var n) && n is >= 0 and <= 6 ? (DayOfWeek?)n : null)
            .Where(d => d is not null).Select(d => d!.Value).Distinct().ToList();

    internal static string FormatDays(IEnumerable<DayOfWeek> days) =>
        string.Join(",", days.Distinct().OrderBy(d => d == DayOfWeek.Sunday ? 7 : (int)d).Select(d => (int)d));

    // ------------------------------------------------------------------ details

    public async Task<ClassDetailsViewModel?> GetDetailsAsync(int classId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var c = await db.Classes.AsNoTracking()
            .Include(x => x.Module).Include(x => x.Instructor).Include(x => x.Sessions)
            .FirstOrDefaultAsync(x => x.ClassId == classId && (isAdmin || x.InstructorId == userId), ct);
        if (c is null) return null;

        var pending = await db.EnrollmentRemovalRequests.AsNoTracking()
            .Where(r => r.Enrollment!.ClassId == classId && r.Status == RequestStatus.Pending)
            .Select(r => new { r.EnrollmentId, r.RequestId, r.Reason })
            .ToListAsync(ct);

        var enrollments = await db.ClassEnrollments.AsNoTracking()
            .Where(e => e.ClassId == classId)
            .Select(e => new
            {
                e.EnrollmentId, e.LearnerId, e.Learner!.FullName, e.Learner.UserName, e.Learner.Email, e.EnrolledAt,
                e.IsLocked, e.LockReason, e.IsDeleted, e.DeletedAt, e.DeletedById, e.DeleteReason
            })
            .ToListAsync(ct);

        var deleterIds = enrollments.Where(e => e.DeletedById != null).Select(e => e.DeletedById!).Distinct().ToList();
        var deleters = await db.Users.AsNoTracking().Where(u => deleterIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, ct);

        return new ClassDetailsViewModel
        {
            ClassId = c.ClassId,
            Code = c.Code,
            Name = c.Name,
            ModuleName = c.Module?.Name ?? string.Empty,
            InstructorName = c.Instructor?.FullName ?? string.Empty,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            SessionCount = c.SessionCount,
            LockMode = c.LockMode,
            IsLocked = c.IsLockedOn(Today),
            LockReason = c.LockReason,
            IsAdmin = isAdmin,
            Learners = enrollments.Where(e => !e.IsDeleted).OrderBy(e => e.FullName).Select(e =>
            {
                var request = pending.FirstOrDefault(p => p.EnrollmentId == e.EnrollmentId);
                return new EnrollmentRowViewModel
                {
                    EnrollmentId = e.EnrollmentId,
                    LearnerId = e.LearnerId,
                    FullName = e.FullName,
                    UserName = e.UserName ?? string.Empty,
                    Email = e.Email,
                    EnrolledAt = e.EnrolledAt,
                    IsLocked = e.IsLocked,
                    LockReason = e.LockReason,
                    PendingRequestId = request?.RequestId,
                    PendingReason = request?.Reason
                };
            }).ToList(),
            Removed = enrollments.Where(e => e.IsDeleted).OrderByDescending(e => e.DeletedAt).Select(e => new RemovedEnrollmentViewModel
            {
                FullName = e.FullName,
                UserName = e.UserName ?? string.Empty,
                DeletedAt = e.DeletedAt,
                DeletedByName = e.DeletedById is not null && deleters.TryGetValue(e.DeletedById, out var n) ? n : null,
                DeleteReason = e.DeleteReason
            }).ToList(),
            Sessions = c.Sessions.OrderBy(s => s.SessionNumber).Select(ToRow).ToList()
        };
    }

    private static SessionRowViewModel ToRow(ClassSession s) => new()
    {
        SessionId = s.SessionId,
        SessionNumber = s.SessionNumber,
        Date = s.Date,
        StartTime = s.StartTime,
        EndTime = s.EndTime,
        Room = s.Room,
        Content = s.Content
    };

    // ------------------------------------------------------------------ enrollments

    public async Task<OperationResult> EnrollAsync(int classId, string userNames, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var c = await db.Classes.FirstOrDefaultAsync(x => x.ClassId == classId && (isAdmin || x.InstructorId == userId), ct);
        if (c is null) return OperationResult.Fail("Không tìm thấy lớp học hoặc bạn không phụ trách lớp này.");
        if (c.IsLockedOn(Today)) return OperationResult.Fail("Lớp đang bị khoá, không thể thêm học viên.");

        var names = (userNames ?? string.Empty)
            .Split(['\n', '\r', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(200).ToList();
        if (names.Count == 0) return OperationResult.Fail("userNames", "Nhập ít nhất một tên đăng nhập hoặc e-mail.");

        var problems = new List<string>();
        var added = 0;
        foreach (var name in names)
        {
            var user = name.Contains('@') ? await users.FindByEmailAsync(name) : await users.FindByNameAsync(name);
            if (user is null) { problems.Add($"{name}: không tồn tại"); continue; }
            if (!user.IsActive) { problems.Add($"{name}: tài khoản đang bị vô hiệu hoá"); continue; }
            if (!await users.IsInRoleAsync(user, AppRoles.Learner)) { problems.Add($"{name}: không phải học viên"); continue; }
            if (await db.ClassEnrollments.AnyAsync(e => e.ClassId == classId && e.LearnerId == user.Id && !e.IsDeleted, ct))
            {
                problems.Add($"{name}: đã có trong lớp");
                continue;
            }
            db.ClassEnrollments.Add(new ClassEnrollment { ClassId = classId, LearnerId = user.Id, EnrolledById = userId });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(ct);
            await audit.LogAsync(ClassAuditActions.LearnerEnrolled, $"Class #{c.ClassId} {c.Code}", $"{added} learner(s) added");
        }

        return problems.Count == 0
            ? OperationResult.Ok()
            : OperationResult.Fail("userNames", $"Đã thêm {added} học viên. Không thêm được: {string.Join("; ", problems)}.");
    }

    public async Task<SessionEditViewModel?> GetSessionAsync(int sessionId, CancellationToken ct = default) =>
        await db.ClassSessions.AsNoTracking().Where(s => s.SessionId == sessionId).Select(s => new SessionEditViewModel
        {
            SessionId = s.SessionId,
            ClassId = s.ClassId,
            SessionNumber = s.SessionNumber,
            Date = s.Date,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            Room = s.Room,
            Content = s.Content
        }).FirstOrDefaultAsync(ct);

    public async Task<OperationResult> UpdateSessionAsync(SessionEditViewModel form, CancellationToken ct = default)
    {
        var s = await db.ClassSessions.Include(x => x.Class).FirstOrDefaultAsync(x => x.SessionId == form.SessionId, ct);
        if (s is null) return OperationResult.Fail("Không tìm thấy buổi học.");
        if (form.EndTime <= form.StartTime) return OperationResult.Fail(nameof(form.EndTime), "Giờ kết thúc phải sau giờ bắt đầu.");
        if (form.Date.Date < s.Class!.StartDate || form.Date.Date > s.Class.EndDate)
            return OperationResult.Fail(nameof(form.Date), "Ngày học phải nằm trong thời gian của khoá học.");

        s.Date = form.Date.Date;
        s.StartTime = form.StartTime;
        s.EndTime = form.EndTime;
        s.Room = string.IsNullOrWhiteSpace(form.Room) ? null : form.Room.Trim();
        s.Content = string.IsNullOrWhiteSpace(form.Content) ? null : form.Content.Trim();
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ClassAuditActions.SessionUpdated, $"Class #{s.ClassId} session {s.SessionNumber}");
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ lock

    public async Task<OperationResult> SetClassLockAsync(int classId, ClassLockMode mode, string? reason, string adminId,
        CancellationToken ct = default)
    {
        var c = await db.Classes.FirstOrDefaultAsync(x => x.ClassId == classId, ct);
        if (c is null) return OperationResult.Fail("Không tìm thấy lớp học.");
        if (!Enum.IsDefined(mode)) return OperationResult.Fail("Trạng thái khoá không hợp lệ.");

        c.LockMode = mode;
        c.LockReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()[..Math.Min(500, reason.Trim().Length)];
        c.LockChangedAt = clock.GetUtcNow().UtcDateTime;
        c.LockChangedById = adminId;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ClassAuditActions.ClassLockChanged, $"Class #{c.ClassId} {c.Code}", $"{mode}: {c.LockReason}");
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SetEnrollmentLockAsync(int enrollmentId, bool locked, string? reason, string adminId,
        CancellationToken ct = default)
    {
        var e = await db.ClassEnrollments.Include(x => x.Learner).FirstOrDefaultAsync(x => x.EnrollmentId == enrollmentId && !x.IsDeleted, ct);
        if (e is null) return OperationResult.Fail("Không tìm thấy học viên trong lớp.");

        e.IsLocked = locked;
        e.LockReason = locked && !string.IsNullOrWhiteSpace(reason) ? reason.Trim()[..Math.Min(500, reason.Trim().Length)] : null;
        e.LockedAt = locked ? clock.GetUtcNow().UtcDateTime : null;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ClassAuditActions.EnrollmentLockChanged, $"Class #{e.ClassId} learner {e.Learner?.UserName}",
            locked ? $"Locked: {e.LockReason}" : "Unlocked");
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ removal (soft delete)

    public async Task<OperationResult> RemoveEnrollmentAsync(int enrollmentId, string reason, string adminId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            return OperationResult.Fail("reason", "Vui lòng ghi lý do xoá (ít nhất 5 ký tự).");

        var e = await db.ClassEnrollments.Include(x => x.Learner).FirstOrDefaultAsync(x => x.EnrollmentId == enrollmentId && !x.IsDeleted, ct);
        if (e is null) return OperationResult.Fail("Không tìm thấy học viên trong lớp.");

        SoftDelete(e, reason, adminId);
        // Pending requests for this learner are settled by the removal.
        var pending = await db.EnrollmentRemovalRequests
            .Where(r => r.EnrollmentId == enrollmentId && r.Status == RequestStatus.Pending).ToListAsync(ct);
        foreach (var r in pending)
        {
            r.Status = RequestStatus.Approved;
            r.ReviewedById = adminId;
            r.ReviewedAt = clock.GetUtcNow().UtcDateTime;
            r.ReviewNote = "Quản trị viên đã xoá học viên khỏi lớp.";
        }
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ClassAuditActions.EnrollmentRemoved, $"Class #{e.ClassId} learner {e.Learner?.UserName}", e.DeleteReason);
        return OperationResult.Ok();
    }

    private void SoftDelete(ClassEnrollment e, string reason, string adminId)
    {
        e.IsDeleted = true;
        e.DeletedAt = clock.GetUtcNow().UtcDateTime;
        e.DeletedById = adminId;
        e.DeleteReason = reason.Trim()[..Math.Min(500, reason.Trim().Length)];
    }

    public async Task<OperationResult> RequestRemovalAsync(int enrollmentId, string reason, string instructorId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            return OperationResult.Fail("reason", "Vui lòng ghi lý do đề xuất xoá (ít nhất 5 ký tự).");

        var e = await db.ClassEnrollments.Include(x => x.Class).Include(x => x.Learner)
            .FirstOrDefaultAsync(x => x.EnrollmentId == enrollmentId && !x.IsDeleted, ct);
        if (e is null || e.Class!.InstructorId != instructorId)
            return OperationResult.Fail("Không tìm thấy học viên trong lớp bạn phụ trách.");
        if (await db.EnrollmentRemovalRequests.AnyAsync(r => r.EnrollmentId == enrollmentId && r.Status == RequestStatus.Pending, ct))
            return OperationResult.Fail("Đã có một đề xuất xoá học viên này đang chờ duyệt.");

        db.EnrollmentRemovalRequests.Add(new EnrollmentRemovalRequest
        {
            EnrollmentId = enrollmentId,
            RequestedById = instructorId,
            Reason = reason.Trim()[..Math.Min(500, reason.Trim().Length)]
        });
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(ClassAuditActions.RemovalRequested, $"Class #{e.ClassId} learner {e.Learner?.UserName}", reason.Trim());
        return OperationResult.Ok();
    }

    public async Task<PaginatedList<RemovalRequestRowViewModel>> GetRemovalRequestsAsync(RequestStatus? status, int page,
        int pageSize = 15, CancellationToken ct = default)
    {
        var q = db.EnrollmentRemovalRequests.AsNoTracking();
        if (status is { } s) q = q.Where(r => r.Status == s);
        var rows = q.OrderBy(r => r.Status).ThenByDescending(r => r.RequestedAt).Select(r => new RemovalRequestRowViewModel
        {
            RequestId = r.RequestId,
            ClassId = r.Enrollment!.ClassId,
            ClassCode = r.Enrollment.Class!.Code,
            LearnerName = r.Enrollment.Learner!.FullName,
            LearnerUserName = r.Enrollment.Learner.UserName ?? string.Empty,
            RequestedByName = r.RequestedBy!.FullName,
            RequestedAt = r.RequestedAt,
            Reason = r.Reason,
            Status = r.Status,
            ReviewedByName = r.ReviewedBy != null ? r.ReviewedBy.FullName : null,
            ReviewedAt = r.ReviewedAt,
            ReviewNote = r.ReviewNote
        });
        return await PaginatedList<RemovalRequestRowViewModel>.CreateAsync(rows, Math.Max(1, page), pageSize);
    }

    public Task<int> CountPendingRemovalRequestsAsync(CancellationToken ct = default) =>
        db.EnrollmentRemovalRequests.CountAsync(r => r.Status == RequestStatus.Pending, ct);

    public async Task<OperationResult> ReviewRemovalAsync(int requestId, bool approve, string? note, string adminId,
        CancellationToken ct = default)
    {
        var r = await db.EnrollmentRemovalRequests.Include(x => x.Enrollment).ThenInclude(e => e!.Learner)
            .FirstOrDefaultAsync(x => x.RequestId == requestId, ct);
        if (r is null) return OperationResult.Fail("Không tìm thấy đề xuất.");
        if (r.Status != RequestStatus.Pending) return OperationResult.Fail("Đề xuất này đã được xử lý.");
        if (!approve && string.IsNullOrWhiteSpace(note))
            return OperationResult.Fail("note", "Vui lòng ghi lý do từ chối.");

        r.Status = approve ? RequestStatus.Approved : RequestStatus.Rejected;
        r.ReviewedById = adminId;
        r.ReviewedAt = clock.GetUtcNow().UtcDateTime;
        r.ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim()[..Math.Min(500, note.Trim().Length)];
        if (approve && r.Enrollment is { IsDeleted: false } enrollment)
        {
            SoftDelete(enrollment, "Duyệt đề xuất của giảng viên: " + r.Reason, adminId);
        }
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(approve ? ClassAuditActions.RemovalApproved : ClassAuditActions.RemovalRejected,
            $"Class #{r.Enrollment?.ClassId} learner {r.Enrollment?.Learner?.UserName}", r.ReviewNote ?? r.Reason);
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ learner

    public async Task<List<LearnerClassViewModel>> GetLearnerClassesAsync(string learnerId, CancellationToken ct = default)
    {
        var ids = await db.ClassEnrollments.AsNoTracking()
            .Where(e => e.LearnerId == learnerId && !e.IsDeleted).Select(e => e.ClassId).ToListAsync(ct);
        var result = new List<LearnerClassViewModel>();
        foreach (var id in ids)
        {
            var item = await GetLearnerClassAsync(id, learnerId, ct);
            if (item is not null) result.Add(item);
        }
        return result.OrderBy(c => c.IsReadOnly).ThenByDescending(c => c.StartDate).ToList();
    }

    public async Task<LearnerClassViewModel?> GetLearnerClassAsync(int classId, string learnerId, CancellationToken ct = default)
    {
        var e = await db.ClassEnrollments.AsNoTracking()
            .Include(x => x.Class).ThenInclude(c => c!.Module)
            .Include(x => x.Class).ThenInclude(c => c!.Instructor)
            .Include(x => x.Class).ThenInclude(c => c!.Sessions)
            .FirstOrDefaultAsync(x => x.ClassId == classId && x.LearnerId == learnerId && !x.IsDeleted, ct);
        if (e?.Class is null) return null;

        var c = e.Class;
        var today = Today;
        var sessions = c.Sessions.OrderBy(s => s.SessionNumber).Select(ToRow).ToList();
        var classLocked = c.IsLockedOn(today);
        return new LearnerClassViewModel
        {
            ClassId = c.ClassId,
            Code = c.Code,
            Name = c.Name,
            ModuleName = c.Module?.Name ?? string.Empty,
            InstructorName = c.Instructor?.FullName ?? string.Empty,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            IsReadOnly = classLocked || e.IsLocked,
            ReadOnlyReason = classLocked
                ? (c.LockMode == ClassLockMode.Locked ? "Lớp đã bị quản trị viên khoá." : "Khoá học đã kết thúc.")
                : e.IsLocked ? "Tài khoản của bạn trong lớp này đang bị khoá." : null,
            NextSession = sessions.FirstOrDefault(s => s.Date >= today),
            Sessions = sessions
        };
    }
}

public class ClassAccessService(ApplicationDbContext db, TimeProvider clock) : IClassAccessService
{
    public async Task<LearnerClassAccess> GetLearnerAccessAsync(string learnerId, int classId, CancellationToken ct = default)
    {
        var row = await db.ClassEnrollments.AsNoTracking()
            .Where(e => e.ClassId == classId && e.LearnerId == learnerId && !e.IsDeleted)
            .Select(e => new { e.IsLocked, e.Class!.LockMode, e.Class.EndDate })
            .FirstOrDefaultAsync(ct);
        if (row is null) return LearnerClassAccess.None;
        if (ClassLockRules.IsLocked(row.LockMode, row.EndDate, clock.GetLocalNow().Date))
            return new LearnerClassAccess(true, true,
                row.LockMode == ClassLockMode.Locked ? "Lớp đã bị khoá. Bạn chỉ xem được, không nộp bài mới." : "Khoá học đã kết thúc. Bạn chỉ xem được, không nộp bài mới.");
        if (row.IsLocked)
            return new LearnerClassAccess(true, true, "Tài khoản của bạn trong lớp này đang bị khoá. Bạn chỉ xem được, không nộp bài mới.");
        return new LearnerClassAccess(true, false, null);
    }

    public IQueryable<int> EnrolledClassIds(string learnerId) =>
        db.ClassEnrollments.Where(e => e.LearnerId == learnerId && !e.IsDeleted).Select(e => e.ClassId);

    public IQueryable<int> WritableClassIds(string learnerId)
    {
        var today = clock.GetLocalNow().Date;
        return db.ClassEnrollments
            .Where(e => e.LearnerId == learnerId && !e.IsDeleted && !e.IsLocked
                        && !(e.Class!.LockMode == ClassLockMode.Locked || (e.Class.LockMode == ClassLockMode.Auto && e.Class.EndDate < today)))
            .Select(e => e.ClassId);
    }

    public IQueryable<int> InstructorClassIds(string instructorId) =>
        db.Classes.Where(c => c.InstructorId == instructorId).Select(c => c.ClassId);

    public Task<bool> IsInstructorOfAsync(string instructorId, int classId, CancellationToken ct = default) =>
        db.Classes.AnyAsync(c => c.ClassId == classId && c.InstructorId == instructorId, ct);
}
