using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Study;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>"Kế hoạch học": a day-by-day plan up to the exam date (A06).</summary>
[Authorize(Roles = AppRoles.Learner)]
public class StudyPlanController(IStudyPlanService plans) : Controller
{
    private string LearnerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await plans.GetAsync(LearnerId, ct));

    [HttpPost]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] StudyPlanFormViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var (result, leftOut) = await plans.CreateAsync(form, LearnerId, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = "Đã lập kế hoạch học.";
                if (leftOut > 0) TempData["Info"] = $"Không đủ ngày cho {leftOut} chủ đề. Kế hoạch ưu tiên các chủ đề bạn còn yếu.";
                return RedirectToAction(nameof(Index));
            }
            foreach (var e in result.Errors) ModelState.AddModelError("Form." + e.Field, e.Message);
        }
        var model = await plans.GetAsync(LearnerId, ct);
        form.Modules = model.Form.Modules;
        model.Form = form;
        return View(nameof(Index), model);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int id, CancellationToken ct) =>
        await plans.ToggleAsync(id, LearnerId, ct) ? RedirectToAction(nameof(Index)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Delete(CancellationToken ct)
    {
        await plans.DeleteAsync(LearnerId, ct);
        TempData["Success"] = "Đã xoá kế hoạch học.";
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>"Thành tích": points, badges and the class leaderboard (A06).</summary>
[Authorize(Roles = AppRoles.Learner)]
public class AchievementsController(IAchievementService achievements) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await achievements.GetAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct));
}
