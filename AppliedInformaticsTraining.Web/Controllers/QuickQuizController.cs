using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Learner: quick timed quiz per topic and the class leaderboard.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class QuickQuizController(IQuickQuizService quiz, IStudyGameService games) : Controller
{
    private string LearnerId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    // GET /QuickQuiz – topics that can be played, with the learner's best score
    public async Task<IActionResult> Index(CancellationToken ct) => View(await games.GetCatalogAsync(LearnerId, ct));

    [HttpPost]
    public async Task<IActionResult> Start(int topicId, CancellationToken ct)
    {
        var (result, runId) = await quiz.StartAsync(topicId, LearnerId, ct);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Errors[0].Message;
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Play), new { id = runId });
    }

    // GET /QuickQuiz/Play/5
    public async Task<IActionResult> Play(int id, CancellationToken ct)
    {
        var model = await quiz.GetPlayAsync(id, LearnerId, ct);
        if (model != null) return View(model);
        // Already submitted or time is over: close it (a late run scores 0) and show the result.
        return await quiz.SubmitAsync(id, new Dictionary<int, int>(), LearnerId, ct)
            ? RedirectToAction(nameof(Result), new { id })
            : NotFound();
    }

    // POST /QuickQuiz/Submit/5 – A[questionId]=optionId
    [HttpPost]
    public async Task<IActionResult> Submit(int id, [FromForm(Name = "A")] Dictionary<int, int>? answers, CancellationToken ct)
    {
        if (!await quiz.SubmitAsync(id, answers ?? [], LearnerId, ct)) return NotFound();
        return RedirectToAction(nameof(Result), new { id });
    }

    // GET /QuickQuiz/Result/5
    public async Task<IActionResult> Result(int id, CancellationToken ct)
    {
        var model = await quiz.GetResultAsync(id, LearnerId, ct);
        return model is null ? NotFound() : View(model);
    }

    // GET /QuickQuiz/Leaderboard?topicId=3
    public async Task<IActionResult> Leaderboard(int topicId, CancellationToken ct)
    {
        var model = await quiz.GetLeaderboardAsync(topicId, LearnerId, ct);
        return model is null ? NotFound() : View(model);
    }
}
