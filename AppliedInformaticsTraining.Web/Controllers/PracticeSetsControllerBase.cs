using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.PracticeSets;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// Practical bank and practice sets ("Đề luyện tập"), shared by /Admin/PracticeSets and /Instructor/PracticeSets.
/// Area authorization comes from AreaAuthorizationConvention; the service checks ownership and class rights again.
/// Views live in Views/Shared/PracticeSets.
/// </summary>
public abstract class PracticeSetsControllerBase(IPracticeSetService sets) : Controller
{
    protected const string ViewRoot = "~/Views/Shared/PracticeSets/";

    protected abstract bool IsAdmin { get; }

    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index([FromQuery] PracticeSetFilter filter, CancellationToken ct)
    {
        ViewData["IsAdmin"] = IsAdmin;
        ViewData["Filter"] = filter;
        return View(ViewRoot + "Index.cshtml", await sets.SearchAsync(filter, UserId, IsAdmin, ct));
    }

    /// <summary>The shared practical bank, by application and topic (B3).</summary>
    public async Task<IActionResult> Bank([FromQuery] BankFilter filter, CancellationToken ct) =>
        View(ViewRoot + "Bank.cshtml", await sets.GetBankAsync(filter, ct));

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await sets.GetDetailsAsync(id, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Details.cshtml", model);
    }

    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(ViewRoot + "Form.cshtml", await sets.NewFormAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(PracticeSetFormViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var (result, id) = await sets.CreateAsync(form, UserId, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = "Đã tạo đề luyện tập. Bây giờ bạn có thể giao đề cho lớp.";
                return RedirectToAction(nameof(Details), new { id });
            }
            result.AddTo(ModelState, [nameof(form.ExerciseIds)]);
        }
        await sets.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var form = await sets.GetFormAsync(id, UserId, IsAdmin, ct);
        return form is null ? NotFound() : View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, PracticeSetFormViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await sets.UpdateAsync(id, form, UserId, IsAdmin, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = "Đã cập nhật đề luyện tập.";
                return RedirectToAction(nameof(Details), new { id });
            }
            result.AddTo(ModelState, [nameof(form.ExerciseIds)]);
        }
        form.Id = id;
        await sets.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await sets.DeleteAsync(id, UserId, IsAdmin, ct);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Errors[0].Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["Success"] = "Đã xoá đề luyện tập.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Assign(int id, [Bind(Prefix = "Assign")] PracticeAssignInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                                ?? "Dữ liệu giao đề không hợp lệ.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var result = await sets.AssignAsync(id, input, UserId, IsAdmin, ct);
        if (result.Succeeded) TempData["Success"] = "Đã giao đề luyện tập cho lớp.";
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RemoveAssignment(int id, int assignmentId, CancellationToken ct)
    {
        var result = await sets.RemoveAssignmentAsync(assignmentId, UserId, IsAdmin, ct);
        if (result.Succeeded) TempData["Success"] = "Đã gỡ đề khỏi lớp. Bài học viên đã nộp vẫn được giữ.";
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Progress(int id, CancellationToken ct)
    {
        var model = await sets.GetProgressAsync(id, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Progress.cshtml", model);
    }
}
