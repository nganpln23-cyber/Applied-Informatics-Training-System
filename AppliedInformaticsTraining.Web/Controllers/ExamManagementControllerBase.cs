using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// Exam configuration, approval workflow (B5) and results, shared by /Instructor/Exams and /Admin/Exams.
/// Area authorization is added by AreaAuthorizationConvention; every action is checked again by the service.
/// Views live in Views/Shared/ExamManagement. Member 3.
/// </summary>
public abstract class ExamManagementControllerBase(IExamManagementService service, IWebHostEnvironment env) : Controller
{
    protected const string ViewRoot = "~/Views/Shared/ExamManagement/";

    protected abstract bool IsAdmin { get; }

    protected IExamManagementService Service => service;

    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private static readonly string[] FormFields =
    [
        nameof(ExamFormViewModel.Title), nameof(ExamFormViewModel.Rules), nameof(ExamFormViewModel.QuestionIds),
        nameof(ExamFormViewModel.DurationMinutes), nameof(ExamFormViewModel.Attachment)
    ];

    public async Task<IActionResult> Index([FromQuery] ExamListFilter filter, CancellationToken ct)
    {
        ViewData["Filter"] = filter;
        ViewData["IsAdmin"] = IsAdmin;
        ViewData["ReviewCount"] = await service.CountReviewQueueAsync(UserId, IsAdmin, ct);
        return View(ViewRoot + "Index.cshtml", await service.GetExamsAsync(filter, UserId, IsAdmin, ct));
    }

    /// <summary>Exams waiting for this user's review.</summary>
    public async Task<IActionResult> Reviews(int page = 1, CancellationToken ct = default)
    {
        ViewData["IsAdmin"] = IsAdmin;
        return View(ViewRoot + "Reviews.cshtml", await service.GetReviewQueueAsync(UserId, IsAdmin, page, ct));
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await service.GetDetailsAsync(id, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Details.cshtml", model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(ViewRoot + "Form.cshtml", await service.NewFormAsync(ct));

    [HttpPost]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> Create(ExamFormViewModel form, CancellationToken ct)
    {
        form.ExamId = null;
        IgnoreInactiveMode(form);
        if (ModelState.IsValid)
        {
            var (result, examId) = await service.CreateAsync(form, UserId, ct);
            if (result.Succeeded)
            {
                return await AfterSaveAsync(examId, form.SubmitForReview, "Đã lưu đề thi dạng nháp.", ct);
            }
            result.AddTo(ModelState, FormFields);
        }
        await service.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var form = await service.GetFormAsync(id, UserId, IsAdmin, ct);
        if (form is null)
        {
            TempData["Error"] = "Đề thi này không sửa được (chỉ sửa đề Nháp hoặc Bị từ chối mà bạn quản lý).";
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, ExamFormViewModel form, CancellationToken ct)
    {
        form.ExamId = id;
        IgnoreInactiveMode(form);
        if (ModelState.IsValid)
        {
            var result = await service.UpdateAsync(id, form, UserId, IsAdmin, ct);
            if (result.Succeeded)
            {
                return await AfterSaveAsync(id, form.SubmitForReview,
                    "Đã lưu thay đổi. Các lượt làm bài đã bắt đầu vẫn giữ bộ câu hỏi cũ.", ct);
            }
            result.AddTo(ModelState, FormFields);
        }
        await service.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    /// <summary>Only the chosen selection mode is validated: the other mode's inputs are disabled in the page and ignored.</summary>
    private void IgnoreInactiveMode(ExamFormViewModel form)
    {
        var prefix = form.SelectionMode == Models.ExamSelectionMode.Manual
            ? nameof(ExamFormViewModel.Rules)
            : nameof(ExamFormViewModel.QuestionIds);
        foreach (var key in ModelState.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
        {
            ModelState.Remove(key);
        }
        if (form.SelectionMode == Models.ExamSelectionMode.Manual) form.Rules = [];
        else form.QuestionIds = [];
    }

    /// <summary>"Lưu và gửi duyệt": the exam is saved first, so a failed submit only leaves a saved draft.</summary>
    private async Task<IActionResult> AfterSaveAsync(int examId, bool submit, string saved, CancellationToken ct)
    {
        if (!submit)
        {
            TempData["Success"] = saved;
            return RedirectToAction(nameof(Details), new { id = examId });
        }
        var result = await service.SubmitAsync(examId, UserId, IsAdmin, ct);
        if (result.Succeeded) TempData["Success"] = "Đã lưu và gửi đề thi đi duyệt.";
        else TempData["Error"] = "Đã lưu nháp nhưng chưa gửi duyệt được: " + result.Errors[0].Message;
        return RedirectToAction(nameof(Details), new { id = examId });
    }

    [HttpPost]
    public async Task<IActionResult> Submit(int id, CancellationToken ct) =>
        Back(id, await service.SubmitAsync(id, UserId, IsAdmin, ct), "Đã gửi đề thi đi duyệt.");

    [HttpPost]
    public async Task<IActionResult> Withdraw(int id, CancellationToken ct) =>
        Back(id, await service.WithdrawAsync(id, UserId, IsAdmin, ct), "Đã rút đề về trạng thái nháp.");

    [HttpPost]
    public async Task<IActionResult> Approve(int id, string? note, CancellationToken ct) =>
        Back(id, await service.ApproveAsync(id, note, UserId, IsAdmin, ct),
            IsAdmin ? "Đã duyệt đề thi. Có thể phát hành cho lớp." : "Đã duyệt đề thi. Quản trị viên sẽ phát hành.");

    [HttpPost]
    public async Task<IActionResult> Reject(int id, string? reason, CancellationToken ct) =>
        Back(id, await service.RejectAsync(id, reason, UserId, IsAdmin, ct), "Đã từ chối đề thi. Người soạn có thể sửa và gửi lại.");

    [HttpPost]
    public async Task<IActionResult> Reopen(int id, CancellationToken ct) =>
        Back(id, await service.ReopenAsync(id, UserId, IsAdmin, ct), "Đã mở lại đề để sửa. Sửa xong cần gửi duyệt lại.");

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await service.DeleteAsync(id, UserId, IsAdmin, ct);
        if (!result.Succeeded) return Back(id, result, "");
        TempData["Success"] = "Đã xoá đề thi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Private attachment ("Upload đề"): only for people who may open the exam, never a public link.</summary>
    public async Task<IActionResult> Attachment(int id, CancellationToken ct)
    {
        var file = await service.GetAttachmentAsync(id, UserId, IsAdmin, ct);
        if (file is null) return NotFound();
        var fullPath = FileUploadHelper.ResolvePath(file.Value.Path, FileUploadHelper.PrivateRoot(env));
        if (fullPath is null || !System.IO.File.Exists(fullPath)) return NotFound();
        return PhysicalFile(fullPath, FileUploadHelper.ContentType(file.Value.Name), file.Value.Name);
    }

    public async Task<IActionResult> Attempts(int id, [FromQuery] AttemptListFilter filter, CancellationToken ct)
    {
        var model = await service.GetAttemptsAsync(id, filter, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Attempts.cshtml", model);
    }

    public async Task<IActionResult> ExportAttempts(int id, [FromQuery] AttemptListFilter filter, CancellationToken ct) =>
        await service.ExportAttemptsAsync(id, filter, UserId, IsAdmin, ct) is { } file
            ? File(file.Content, ExcelTables.ContentType, file.FileName) : NotFound();

    public async Task<IActionResult> Attempt(int id, CancellationToken ct)
    {
        var model = await service.GetAttemptReviewAsync(id, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Attempt.cshtml", model);
    }

    protected IActionResult Back(int id, OperationResult result, string success)
    {
        if (result.Succeeded) TempData["Success"] = success;
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
