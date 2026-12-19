using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Assistant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// JSON endpoints for the learner's AI help panel (Views/Shared/_AssistantPanel.cshtml + wwwroot/js/assistant.js).
/// Antiforgery is checked globally, so the script sends the RequestVerificationToken header.
/// </summary>
[Authorize(Roles = AppRoles.Learner)]
[Route("Assistant")]
public class AssistantController(IAssistantService assistant, UserManager<ApplicationUser> users) : Controller
{
    [HttpPost("Hint")]
    public async Task<IActionResult> Hint([FromBody] AssistantRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(AssistantReply.Error("Yêu cầu không hợp lệ."));
        if (await assistant.IsInActiveExamAsync(users.GetUserId(User)!, ct)) return ExamLocked();
        return Json(await assistant.GetHintAsync(users.GetUserId(User)!, request.QuestionId, ct));
    }

    [HttpPost("Explain")]
    public async Task<IActionResult> Explain([FromBody] AssistantRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(AssistantReply.Error("Yêu cầu không hợp lệ."));
        if (await assistant.IsInActiveExamAsync(users.GetUserId(User)!, ct)) return ExamLocked();
        var selected = request.SelectedOptionIds.Distinct().Take(10).ToList();
        return Json(await assistant.ExplainAsync(users.GetUserId(User)!, request.QuestionId, selected, ct));
    }

    /// <summary>No AI help while an exam attempt is in progress: the request is refused (403).</summary>
    private ObjectResult ExamLocked() =>
        StatusCode(StatusCodes.Status403Forbidden, AssistantReply.Error("Trợ lý AI tạm khóa trong lúc bạn đang làm bài thi."));
}
