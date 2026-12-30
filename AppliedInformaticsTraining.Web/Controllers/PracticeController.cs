using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Practice;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Practice mode (Member 3): choose a module/topic, answer, see correctness and explanation immediately.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class PracticeController(
    IPracticeService practice,
    IAssistantService assistant,
    UserManager<ApplicationUser> users) : Controller
{
    private string LearnerId => users.GetUserId(User)!;

    /// <summary>
    /// /Practice                    - choose a module / topic
    /// /Practice?topicId=5          - practise one topic (links from Member 5's Recommended page)
    /// /Practice?moduleId=2         - mixed questions from one module
    /// /Practice?mode=mixed         - mixed questions from all modules of the learner's classes
    /// /Practice?mode=review        - adaptive set: due reviews + weak topics
    /// </summary>
    public async Task<IActionResult> Index(string? mode, int? topicId, int? moduleId, int count = 0, CancellationToken ct = default)
    {
        if (topicId is null && moduleId is null && mode?.ToLowerInvariant() is not ("review" or "mixed"))
        {
            return View(await practice.GetCatalogAsync(LearnerId, ct));
        }

        var effectiveMode = moduleId is not null && topicId is null && mode is null ? "module" : mode;
        var session = await practice.BuildSessionAsync(LearnerId, effectiveMode, topicId, moduleId, count, ct);
        session.AiConfigured = assistant.IsConfigured;
        return View("Session", session);
    }

    /// <summary>Grades one answer (JSON). Called by wwwroot/js/practice.js with the antiforgery token header.</summary>
    [HttpPost]
    public async Task<IActionResult> Check([FromBody] PracticeAnswerRequest request, CancellationToken ct) =>
        Json(await practice.CheckAnswerAsync(LearnerId, request, ct));
}
