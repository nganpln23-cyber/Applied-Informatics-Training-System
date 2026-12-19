using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Classes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AppliedInformaticsTraining.Web.Data;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// Class pages shared by /Admin/Classes (every class) and /Instructor/Classes (classes the instructor teaches).
/// Area authorization comes from AreaAuthorizationConvention; the service checks class ownership again.
/// Views live in Views/Shared/ClassManagement.
/// </summary>
public abstract class ClassManagementControllerBase(IClassService classes, ApplicationDbContext db) : Controller
{
    protected const string ViewRoot = "~/Views/Shared/ClassManagement/";

    protected abstract bool IsAdmin { get; }

    protected IClassService Classes => classes;

    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index([FromQuery] ClassFilter filter, CancellationToken ct)
    {
        var model = new ClassIndexViewModel
        {
            Filter = filter,
            IsAdmin = IsAdmin,
            Classes = await classes.SearchAsync(filter, UserId, IsAdmin, 15, ct),
            Modules = await db.Modules.AsNoTracking().OrderBy(m => m.Name)
                .Select(m => new SelectListItem(m.Name, m.ModuleId.ToString())).ToListAsync(ct)
        };
        return View(ViewRoot + "Index.cshtml", model);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await classes.GetDetailsAsync(id, UserId, IsAdmin, ct);
        return model is null ? NotFound() : View(ViewRoot + "Details.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> Enroll(int id, string userNames, CancellationToken ct)
    {
        var result = await classes.EnrollAsync(id, userNames, UserId, IsAdmin, ct);
        if (result.Succeeded) TempData["Success"] = "Đã thêm học viên vào lớp.";
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    protected IActionResult BackToDetails(int classId, OperationResult result, string success)
    {
        if (result.Succeeded) TempData["Success"] = success;
        else TempData["Error"] = result.Errors[0].Message;
        return RedirectToAction(nameof(Details), new { id = classId });
    }
}
