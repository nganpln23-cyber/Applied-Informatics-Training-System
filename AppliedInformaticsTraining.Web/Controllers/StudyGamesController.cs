using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.StudyGames;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Learner: review games (flashcard, matching, fill in the blank, true/false, ordering) of their open classes.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class StudyGamesController(IStudyGameService games) : Controller
{
    private string LearnerId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    // GET /StudyGames
    public async Task<IActionResult> Index(CancellationToken ct) => View(await games.GetCatalogAsync(LearnerId, ct));

    // GET /StudyGames/Play/5
    public async Task<IActionResult> Play(int id, CancellationToken ct)
    {
        var model = await games.GetPlayAsync(id, LearnerId, ct);
        return model is null ? NotFound() : View(model);
    }

    // POST /StudyGames/Play/5 – Answers[itemId]=text, Order[i]=step, Known=itemId..., Seconds
    [HttpPost]
    // Parameter is not named "answers": the "Answers[..]" form keys would be taken as its prefix.
    public async Task<IActionResult> Play(int id, GameAnswers submission, CancellationToken ct)
    {
        var playId = await games.SubmitAsync(id, submission ?? new GameAnswers(), LearnerId, ct);
        return playId is null ? NotFound() : RedirectToAction(nameof(Result), new { id = playId });
    }

    // GET /StudyGames/Result/7
    public async Task<IActionResult> Result(int id, CancellationToken ct)
    {
        var model = await games.GetResultAsync(id, LearnerId, ct);
        return model is null ? NotFound() : View(model);
    }
}
