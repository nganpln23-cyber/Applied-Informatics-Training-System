using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Timed examinations for learners (Member 3). Every action checks that the attempt belongs to the signed-in learner.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class ExaminationController(
    IExaminationService exams,
    IAssistantService assistant,
    UserManager<ApplicationUser> users) : Controller
{
    private string LearnerId => users.GetUserId(User)!;

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await exams.GetAvailableExamsAsync(LearnerId, ct));

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var exam = await exams.GetExamAsync(id, LearnerId, ct);
        return exam is null ? NotFound() : View(exam);
    }

    [HttpPost]
    public async Task<IActionResult> Start(int id, CancellationToken ct)
    {
        var (result, attemptId) = await exams.StartAsync(id, LearnerId, ct);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Errors[0].Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        return RedirectToAction(nameof(Take), new { id = attemptId });
    }

    public async Task<IActionResult> Take(int id, CancellationToken ct)
    {
        var model = await exams.GetTakeModelAsync(id, LearnerId, ct);
        if (model is null)
        {
            return NotFound();
        }
        if (model.IsFinished)
        {
            TempData["Info"] = "Lượt làm bài này đã được nộp.";
            return RedirectToAction(nameof(Result), new { id });
        }
        return View(model);
    }

    /// <summary>Background auto-save (JSON body: { attemptId, answers: { attemptQuestionId: [optionIds] } }).</summary>
    [HttpPost]
    public async Task<IActionResult> Save([FromBody] ExamAnswersRequest request, CancellationToken ct)
    {
        if (request is null) return BadRequest(); // malformed JSON body
        await exams.RecordTimesAsync(request.AttemptId, LearnerId, request.Times, ct);
        var result = await exams.SaveAnswersAsync(request.AttemptId, LearnerId, request.Answers ?? [], ct);
        return Json(new { ok = result.Ok, expired = result.Expired, remainingSeconds = result.RemainingSeconds, message = result.Message });
    }

    /// <summary>Manual submit, or the automatic submit sent by the timer. The form carries the latest answers as JSON.</summary>
    [HttpPost]
    public async Task<IActionResult> Submit(int id, string? answersJson, string? timesJson, CancellationToken ct)
    {
        await exams.RecordTimesAsync(id, LearnerId, ExamAnswersRequest.Parse<int>(timesJson), ct);
        var answers = ExamAnswersRequest.Parse(answersJson);
        var result = await exams.SubmitAsync(id, LearnerId, answers, ct);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Errors[0].Message;
            return RedirectToAction(nameof(Take), new { id });
        }
        TempData["Success"] = "Bài thi đã được nộp và chấm điểm.";
        return RedirectToAction(nameof(Result), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> TabHidden([FromBody] ExamAnswersRequest request, CancellationToken ct)
    {
        if (request is null) return BadRequest();
        await exams.LogTabHiddenAsync(request.AttemptId, LearnerId, ct);
        return Json(new { ok = true });
    }

    /// <summary>Sent by exam.js when the browser is back online after losing the connection.</summary>
    [HttpPost]
    public async Task<IActionResult> Reconnected([FromBody] ExamReconnectRequest request, CancellationToken ct)
    {
        if (request is null) return BadRequest();
        await exams.LogReconnectedAsync(request.AttemptId, LearnerId, request.OfflineSeconds, ct);
        return Json(new { ok = true });
    }

    public async Task<IActionResult> Result(int id, CancellationToken ct)
    {
        var model = await exams.GetResultAsync(id, LearnerId, ct);
        if (model is null)
        {
            // Not the learner's attempt, or still in progress.
            var take = await exams.GetTakeModelAsync(id, LearnerId, ct);
            return take is { IsFinished: false } ? RedirectToAction(nameof(Take), new { id }) : NotFound();
        }
        ViewData["AiConfigured"] = assistant.IsConfigured;
        return View(model);
    }

    /// <summary>"Phiếu điểm": PDF of the learner's own finished attempt.</summary>
    public async Task<IActionResult> ResultSlip(int id, CancellationToken ct) =>
        await exams.GetResultAsync(id, LearnerId, ct) is { } attempt
            ? File(ExamPdf.ResultSlip(attempt), "application/pdf", $"phieu-diem-{id}.pdf") : NotFound();

    /// <summary>Certificate of completion, only for a passed attempt.</summary>
    public async Task<IActionResult> Certificate(int id, CancellationToken ct) =>
        await exams.GetResultAsync(id, LearnerId, ct) is { IsPassed: true } attempt
            ? File(ExamPdf.Certificate(attempt), "application/pdf", $"chung-nhan-{id}.pdf") : NotFound();

    public async Task<IActionResult> History([FromQuery] AttemptListFilter filter, CancellationToken ct) =>
        View(await exams.GetHistoryAsync(LearnerId, filter, ct));
}

public class ExamReconnectRequest
{
    public int AttemptId { get; set; }
    public int OfflineSeconds { get; set; }
}

public class ExamAnswersRequest
{
    public int AttemptId { get; set; }

    /// <summary>attemptQuestionId -> selected attempt option ids.</summary>
    public Dictionary<int, int[]>? Answers { get; set; }

    /// <summary>attemptQuestionId -> seconds on screen so far.</summary>
    public Dictionary<int, int>? Times { get; set; }

    public static Dictionary<int, int[]>? Parse(string? json) => Parse<int[]>(json);

    public static Dictionary<int, T>? Parse<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 200_000)
        {
            return null;
        }
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<Dictionary<int, T>>(json);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
