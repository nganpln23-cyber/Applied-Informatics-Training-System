using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Progress;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Learner progress pages (Member 5): topic mastery, activity history and recommended practice.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class ProgressController(
    IProgressService progress,
    IAdaptivePracticeService adaptive,
    IAssistantService assistant,
    ApplicationDbContext db,
    UserManager<ApplicationUser> users) : Controller
{
    private string LearnerId => users.GetUserId(User)!;

    public async Task<IActionResult> Index([FromQuery] TopicFilter filter, CancellationToken ct) =>
        View(await progress.GetTopicMasteryAsync(LearnerId, filter, ct));

    public async Task<IActionResult> Activity([FromQuery] ActivityFilter filter, CancellationToken ct)
    {
        var model = new ActivityIndexViewModel
        {
            Filter = filter,
            Items = await progress.GetActivityAsync(LearnerId, filter, 15, ct),
            Topics = (await db.Topics.AsNoTracking()
                    .Where(t => t.IsActive)
                    .OrderBy(t => t.Module!.Name).ThenBy(t => t.Name)
                    .Select(t => new { t.TopicId, Name = t.Module!.Name + " / " + t.Name })
                    .ToListAsync(ct))
                .Select(t => (t.TopicId, t.Name)).ToList()
        };
        return View(model);
    }

    public async Task<IActionResult> Recommended(CancellationToken ct)
    {
        ViewData["AiConfigured"] = assistant.IsConfigured;
        return View(await adaptive.GetRecommendationsAsync(LearnerId, 5, ct));
    }

    /// <summary>
    /// JSON list of question ids for an adaptive practice set (due reviews, then weak topics).
    /// For Member 3's practice page: load the questions with IQuestionSelectionService, never with IsCorrect.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> AdaptiveSet(int count = 10, CancellationToken ct = default) =>
        Json(new { questionIds = await adaptive.GetAdaptiveQuestionIdsAsync(LearnerId, count, ct) });
}
