using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>
/// Administrator: every exam, plus the Admin-only steps of the approval workflow (B5): assign an instructor to
/// prepare an exam, delegate the review to an instructor, publish an approved exam to classes, unpublish.
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ExamsController(IExamManagementService service, IWebHostEnvironment env) : ExamManagementControllerBase(service, env)
{
    protected override bool IsAdmin => true;

    [HttpGet]
    public async Task<IActionResult> Assign(CancellationToken ct) =>
        View(ViewRoot + "Assign.cshtml", await Service.NewAssignFormAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Assign(ExamAssignViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var (result, examId) = await Service.AssignAsync(form, UserId, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = "Đã giao soạn đề. Giảng viên sẽ thấy đề này trong danh sách đề thi của mình.";
                return RedirectToAction(nameof(Details), new { id = examId });
            }
            result.AddTo(ModelState, nameof(form.AssignedToId), nameof(form.DueDate));
        }
        await Service.FillAssignLookupsAsync(form, ct);
        return View(ViewRoot + "Assign.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> AssignReviewer(int id, string? reviewerId, CancellationToken ct) =>
        Back(id, await Service.AssignReviewerAsync(id, reviewerId, UserId, ct),
            string.IsNullOrEmpty(reviewerId) ? "Đã bỏ giao người duyệt thay." : "Đã giao giảng viên duyệt thay.");

    [HttpPost]
    public async Task<IActionResult> Publish(int id, List<int> classIds, CancellationToken ct) =>
        Back(id, await Service.PublishAsync(id, classIds, UserId, isAdmin: true, ct), "Đã phát hành đề thi cho các lớp đã chọn.");

    [HttpPost]
    public async Task<IActionResult> Unpublish(int id, CancellationToken ct) =>
        Back(id, await Service.UnpublishAsync(id, UserId, ct), "Đã gỡ phát hành. Kết quả các lượt đã làm vẫn được giữ.");
}
