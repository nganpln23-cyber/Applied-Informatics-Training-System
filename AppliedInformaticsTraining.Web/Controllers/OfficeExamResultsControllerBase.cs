using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Results of the Office exams for staff, shared by /Admin/OfficeExams and /Instructor/OfficeExams. Views: Views/Shared/OfficeExams.</summary>
public abstract class OfficeExamResultsControllerBase(IOfficeExamService exams, IWebHostEnvironment env) : Controller
{
    private const string ViewRoot = "~/Views/Shared/OfficeExams/";

    protected abstract bool IsAdmin { get; }

    private OfficeExamViewer Viewer => new(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty, IsAdmin ? OfficeExamRole.Admin : OfficeExamRole.Instructor);

    public async Task<IActionResult> Index(string? search, string? examKey, int page = 1, CancellationToken ct = default) =>
        View(ViewRoot + "Index.cshtml", await exams.SearchAsync(Viewer, search, examKey, page, ct));

    public async Task<IActionResult> Attempt(int id, CancellationToken ct)
    {
        var result = await exams.GetResultAsync(id, Viewer, ct);
        return result is null ? NotFound() : View(ViewRoot + "Attempt.cshtml", result);
    }

    /// <summary>The file the learner uploaded for a project.</summary>
    public async Task<IActionResult> Download(int id, int project, CancellationToken ct)
    {
        var file = (await exams.GetResultAsync(id, Viewer, ct))?.Files.GetValueOrDefault(project);
        var path = FileUploadHelper.ResolvePath(file?.FilePath, FileUploadHelper.PrivateRoot(env));
        return path is null || !System.IO.File.Exists(path) ? NotFound() : PhysicalFile(path, FileUploadHelper.ContentType(path), file!.OriginalFileName);
    }
}
