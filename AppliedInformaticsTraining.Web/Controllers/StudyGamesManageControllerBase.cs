using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.StudyGames;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// Review games authoring and the quick quiz leaderboard, shared by /Admin/StudyGames and /Instructor/StudyGames.
/// Area authorization comes from AreaAuthorizationConvention; the services check the author (or admin) again.
/// Views: Views/Shared/StudyGames.
/// </summary>
public abstract class StudyGamesManageControllerBase(IStudyGameService games, IQuickQuizService quiz) : Controller
{
    protected const string ViewRoot = "~/Views/Shared/StudyGames/";

    protected abstract bool IsAdmin { get; }

    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index([FromQuery] GameFilter filter, CancellationToken ct) =>
        View(ViewRoot + "Index.cshtml", await games.SearchAsync(filter, UserId, IsAdmin, ct));

    public async Task<IActionResult> Create(int? topicId, CancellationToken ct) =>
        View(ViewRoot + "Form.cshtml", await games.NewFormAsync(topicId, ct));

    [HttpPost]
    public Task<IActionResult> Create(GameFormViewModel form, CancellationToken ct) => SaveAsync(form, ct);

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var form = await games.GetFormAsync(id, UserId, IsAdmin, ct);
        return form is null ? NotFound() : View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, GameFormViewModel form, CancellationToken ct)
    {
        form.Id = id;
        return SaveAsync(form, ct);
    }

    private async Task<IActionResult> SaveAsync(GameFormViewModel form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var (result, id) = await games.SaveAsync(form, UserId, IsAdmin, ct);
            if (result.Succeeded)
            {
                TempData["Success"] = form.IsPublished ? "Đã lưu và công bố trò chơi." : "Đã lưu trò chơi (bản nháp, học viên chưa thấy).";
                return RedirectToAction(nameof(Details), new { id });
            }
            result.AddTo(ModelState, [nameof(form.TopicId), nameof(form.Type)]);
        }
        await games.FillLookupsAsync(form, ct);
        return View(ViewRoot + "Form.cshtml", form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await games.DeleteAsync(id, UserId, IsAdmin, ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Đã xoá trò chơi." : result.Errors[0].Message;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await games.GetDetailsAsync(id, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Details.cshtml", model);
    }

    // Quick quiz ranking of a class in a topic (instructor: own classes; admin: all classes).
    public async Task<IActionResult> Leaderboard(int? classId, int? topicId, CancellationToken ct) =>
        View(ViewRoot + "Leaderboard.cshtml", await quiz.GetStaffLeaderboardAsync(classId, topicId, UserId, IsAdmin, ct));
}
