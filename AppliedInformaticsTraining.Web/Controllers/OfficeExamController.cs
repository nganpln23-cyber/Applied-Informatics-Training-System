using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.OfficeExams;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>MOS-style exams done in Word, Excel or PowerPoint (learner side).</summary>
[Authorize(Roles = AppRoles.Learner)]
public class OfficeExamController(IOfficeExamService exams, UserManager<ApplicationUser> users) : Controller
{
    private string LearnerId => users.GetUserId(User)!;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await exams.GetCardsAsync(LearnerId, ct));

    public async Task<IActionResult> Details(string id, CancellationToken ct)
    {
        var card = (await exams.GetCardsAsync(LearnerId, ct)).FirstOrDefault(c => c.Exam.Key == id);
        return card is null ? NotFound() : View(card);
    }

    [HttpPost]
    public async Task<IActionResult> Start(string id, CancellationToken ct)
    {
        var (result, attemptId) = await exams.StartAsync(id, LearnerId, ct);
        if (result.Succeeded) return RedirectToAction(nameof(Take), new { id = attemptId });
        TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Take(int id, CancellationToken ct)
    {
        if (await exams.GetTakeAsync(id, LearnerId, ct) is not { } found) return NotFound();
        return found.IsFinished ? RedirectToAction(nameof(Result), new { id }) : View(found.Take);
    }

    /// <summary>Starter file of a project; only during the learner's own exam.</summary>
    public async Task<IActionResult> Starter(int id, int project, CancellationToken ct)
    {
        if (await exams.GetTakeAsync(id, LearnerId, ct) is not { Take: { } take }) return NotFound();
        if (project < 1 || project > take.Exam.Projects.Count) return NotFound();
        var p = take.Exam.Projects[project - 1];
        return File(p.ReadStarter(), FileUploadHelper.ContentType(p.File), DownloadName(take.Exam, project));
    }

    public static string DownloadName(OfficeExam exam, int project) => $"MOS-{exam.App}-DuAn{project}{Path.GetExtension(exam.Projects[project - 1].File)}";

    [HttpPost]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int id, int project, IFormFile? file, CancellationToken ct)
    {
        var result = await exams.UploadAsync(id, project, file, LearnerId, ct);
        if (result.Succeeded) TempData["Success"] = $"Đã nhận tệp của dự án {project}.";
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Take), null, new { id }, $"du-an-{project}");
    }

    [HttpPost]
    public async Task<IActionResult> Submit(int id, CancellationToken ct) =>
        await exams.SubmitAsync(id, LearnerId, ct) ? RedirectToAction(nameof(Result), new { id }) : NotFound();

    public async Task<IActionResult> Result(int id, CancellationToken ct)
    {
        var result = await exams.GetResultAsync(id, new(LearnerId, OfficeExamRole.Learner), ct);
        return result is null ? NotFound() : View(result);
    }
}
