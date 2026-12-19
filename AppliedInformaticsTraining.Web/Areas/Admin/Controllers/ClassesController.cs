using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Classes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>Administrator: create classes, timetable, lock / unlock, remove learners (soft delete).</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ClassesController(IClassService classes, ApplicationDbContext db) : ClassManagementControllerBase(classes, db)
{
    private static readonly string[] FormFields =
    [
        nameof(ClassFormViewModel.Code), nameof(ClassFormViewModel.ModuleId), nameof(ClassFormViewModel.InstructorId),
        nameof(ClassFormViewModel.EndDate), nameof(ClassFormViewModel.RegenerateSessions)
    ];

    protected override bool IsAdmin => true;

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct) => View(ViewRoot + "Form.cshtml", await Classes.NewFormAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(ClassFormViewModel form, CancellationToken ct)
    {
        form.ClassId = null;
        if (ModelState.IsValid)
        {
            var (result, classId) = await Classes.CreateAsync(form, UserId, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Đã tạo lớp {form.Code.ToUpperInvariant()} với {form.SessionCount} buổi học.";
                return RedirectToAction(nameof(Details), new { id = classId });
            }
            result.AddTo(ModelState, FormFields);
        }
        await Classes.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var form = await Classes.GetFormAsync(id, ct);
        return form is null ? NotFound() : View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ClassFormViewModel form, CancellationToken ct)
    {
        form.ClassId = id;
        if (ModelState.IsValid)
        {
            var result = await Classes.UpdateAsync(form, UserId, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = "Đã cập nhật lớp học.";
                return RedirectToAction(nameof(Details), new { id });
            }
            result.AddTo(ModelState, FormFields);
        }
        await Classes.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpGet]
    public async Task<IActionResult> EditSession(int id, CancellationToken ct)
    {
        var form = await Classes.GetSessionAsync(id, ct);
        return form is null ? NotFound() : View(ViewRoot + "EditSession.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> EditSession(int id, SessionEditViewModel form, CancellationToken ct)
    {
        form.SessionId = id;
        if (ModelState.IsValid)
        {
            var result = await Classes.UpdateSessionAsync(form, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Đã cập nhật buổi {form.SessionNumber}.";
                return RedirectToAction(nameof(Details), new { id = form.ClassId });
            }
            result.AddTo(ModelState, nameof(form.Date), nameof(form.EndTime));
        }
        return View(ViewRoot + "EditSession.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> SetLock(int id, ClassLockMode mode, string? reason, CancellationToken ct) =>
        BackToDetails(id, await Classes.SetClassLockAsync(id, mode, reason, UserId, ct), mode switch
        {
            ClassLockMode.Locked => "Đã khoá lớp. Học viên chỉ xem được, không nộp bài mới.",
            ClassLockMode.Unlocked => "Đã mở lớp thủ công.",
            _ => "Lớp sẽ tự khoá sau ngày kết thúc khoá học."
        });

    [HttpPost]
    public async Task<IActionResult> LockLearner(int id, int enrollmentId, bool locked, string? reason, CancellationToken ct) =>
        BackToDetails(id, await Classes.SetEnrollmentLockAsync(enrollmentId, locked, reason, UserId, ct),
            locked ? "Đã khoá học viên trong lớp (dữ liệu được giữ nguyên)." : "Đã mở khoá học viên.");

    /// <summary>Soft delete of a learner added by mistake. Confirmed in the browser and a reason is required.</summary>
    [HttpPost]
    public async Task<IActionResult> RemoveLearner(int id, int enrollmentId, string reason, CancellationToken ct) =>
        BackToDetails(id, await Classes.RemoveEnrollmentAsync(enrollmentId, reason, UserId, ct),
            "Đã xoá học viên khỏi lớp. Thao tác được ghi vào nhật ký.");
}

/// <summary>Administrator: approve or reject instructors' requests to remove a learner from a class.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class RemovalRequestsController(IClassService classes) : Controller
{
    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;

    /// <param name="status">Pending (default when missing), Approved, Rejected, or "all".</param>
    public async Task<IActionResult> Index(string? status, int page = 1, CancellationToken ct = default)
    {
        RequestStatus? filter = string.IsNullOrEmpty(status) ? RequestStatus.Pending
            : Enum.TryParse<RequestStatus>(status, out var s) ? s : null;
        return View("~/Views/Shared/ClassManagement/RemovalRequests.cshtml", new RemovalRequestIndexViewModel
        {
            Status = filter,
            Requests = await classes.GetRemovalRequestsAsync(filter, page, 15, ct)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Review(int id, bool approve, string? note, CancellationToken ct)
    {
        var result = await classes.ReviewRemovalAsync(id, approve, note, UserId, ct);
        if (result.Succeeded) TempData["Success"] = approve ? "Đã duyệt: học viên đã được xoá khỏi lớp." : "Đã từ chối đề xuất.";
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Index));
    }
}
