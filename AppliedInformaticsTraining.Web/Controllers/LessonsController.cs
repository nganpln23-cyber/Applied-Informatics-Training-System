using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Learner: theory lessons of the modules of their classes, read slide by slide.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class LessonsController(ILessonService lessons) : Controller
{
    private string LearnerId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    // GET /Lessons
    public async Task<IActionResult> Index(CancellationToken ct) => View(await lessons.GetCatalogAsync(LearnerId, ct));

    // GET /Lessons/Read/5?slide=2
    public async Task<IActionResult> Read(int id, int slide = 1, CancellationToken ct = default)
    {
        var model = await lessons.ReadAsync(id, slide, LearnerId, ct);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id, CancellationToken ct)
    {
        if (!await lessons.CompleteAsync(id, LearnerId, ct)) return NotFound();
        TempData["Success"] = "Bạn đã hoàn thành bài học. Hãy luyện vài câu hỏi để ghi nhớ lâu hơn!";
        return RedirectToAction(nameof(Read), new { id, slide = int.MaxValue });
    }
}
