using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Lessons;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// Theory lessons authoring, shared by /Admin/Lessons and /Instructor/Lessons. Area authorization comes from
/// AreaAuthorizationConvention; the service checks the author (or admin) again. Views: Views/Shared/Lessons.
/// </summary>
public abstract class LessonsManageControllerBase(ILessonService lessons) : Controller
{
    protected const string ViewRoot = "~/Views/Shared/Lessons/";

    protected abstract bool IsAdmin { get; }

    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index([FromQuery] LessonFilter filter, CancellationToken ct)
    {
        ViewData["IsAdmin"] = IsAdmin;
        return View(ViewRoot + "Index.cshtml", await lessons.SearchAsync(filter, UserId, IsAdmin, ct));
    }

    public async Task<IActionResult> Create(int? topicId, CancellationToken ct) =>
        View(ViewRoot + "Form.cshtml", await lessons.NewFormAsync(topicId, ct));

    // Slides carry images as data URLs: allow a larger form than the default 4 MB per value / 128 MB per body.
    [HttpPost]
    [RequestFormLimits(ValueLengthLimit = 5_000_000)]
    public Task<IActionResult> Create(LessonFormViewModel form, CancellationToken ct) => SaveAsync(form, ct);

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var form = await lessons.GetFormAsync(id, UserId, IsAdmin, ct);
        return form is null ? NotFound() : View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    [RequestFormLimits(ValueLengthLimit = 5_000_000)]
    public Task<IActionResult> Edit(int id, LessonFormViewModel form, CancellationToken ct)
    {
        form.Id = id;
        return SaveAsync(form, ct);
    }

    private async Task<IActionResult> SaveAsync(LessonFormViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var (result, id) = await lessons.SaveAsync(form, UserId, IsAdmin, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = form.IsPublished ? "Đã lưu và công bố bài học." : "Đã lưu bài học (bản nháp, học viên chưa thấy).";
                return RedirectToAction(nameof(Preview), new { id });
            }
            result.AddTo(ModelState, [nameof(form.TopicId)]);
        }
        await lessons.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await lessons.DeleteAsync(id, UserId, IsAdmin, ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Đã xoá bài học." : result.Errors[0].Message;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Preview(int id, int slide = 1, CancellationToken ct = default)
    {
        var model = await lessons.GetPreviewAsync(id, slide, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Preview.cshtml", model);
    }
}
