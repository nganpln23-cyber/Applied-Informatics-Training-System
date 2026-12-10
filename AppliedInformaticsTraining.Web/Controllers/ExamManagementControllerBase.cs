using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// Exam configuration and results, shared by /Instructor/Exams (own exams) and /Admin/Exams (all exams).
/// Area authorization is added by AreaAuthorizationConvention. Views live in Views/Shared/ExamManagement. Member 3.
/// </summary>
public abstract class ExamManagementControllerBase(IExamManagementService service) : Controller
{
    private const string ViewRoot = "~/Views/Shared/ExamManagement/";

    protected abstract bool IsAdmin { get; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private static readonly string[] FormFields =
        [nameof(ExamFormViewModel.Title), nameof(ExamFormViewModel.Rules), nameof(ExamFormViewModel.DurationMinutes)];

    public async Task<IActionResult> Index([FromQuery] ExamListFilter filter, CancellationToken ct)
    {
        ViewData["Filter"] = filter;
        ViewData["IsAdmin"] = IsAdmin;
        return View(ViewRoot + "Index.cshtml", await service.GetExamsAsync(filter, UserId, IsAdmin, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(ViewRoot + "Form.cshtml", await service.NewFormAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(ExamFormViewModel form, CancellationToken ct)
    {
        form.ExamId = null;
        if (ModelState.IsValid)
        {
            var (result, examId) = await service.CreateAsync(form, UserId, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = form.IsPublished ? "Exam created and published." : "Exam saved as a draft.";
                return RedirectToAction(nameof(Index));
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
        return form is null ? NotFound() : View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ExamFormViewModel form, CancellationToken ct)
    {
        form.ExamId = id;
        if (ModelState.IsValid)
        {
            var result = await service.UpdateAsync(id, form, UserId, IsAdmin, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = "Exam updated. Attempts that already started keep their original questions.";
                return RedirectToAction(nameof(Index));
            }
            result.AddTo(ModelState, FormFields);
        }
        await service.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> TogglePublish(int id, CancellationToken ct)
    {
        var result = await service.TogglePublishAsync(id, UserId, IsAdmin, ct);
        if (result.Succeeded) TempData["Success"] = "Publication status changed.";
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await service.DeleteAsync(id, UserId, IsAdmin, ct);
        if (result.Succeeded) TempData["Success"] = "Exam deleted.";
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Attempts(int id, [FromQuery] AttemptListFilter filter, CancellationToken ct)
    {
        var model = await service.GetAttemptsAsync(id, filter, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Attempts.cshtml", model);
    }

    public async Task<IActionResult> Attempt(int id, CancellationToken ct)
    {
        var model = await service.GetAttemptReviewAsync(id, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Attempt.cshtml", model);
    }
}
