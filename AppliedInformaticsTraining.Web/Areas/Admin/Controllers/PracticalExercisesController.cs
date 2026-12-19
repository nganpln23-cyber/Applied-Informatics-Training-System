using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin: create / edit / delete any exercise of the practical bank and see / grade every submission.
/// Reuses Member 4's instructor controller and its views (Areas/Instructor/Views/PracticalExercises).
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class PracticalExercisesController(ApplicationDbContext context, IWebHostEnvironment env, IProgressService progress,
    IAuditService audit, IPracticalAccessService access)
    : Instructor.Controllers.PracticalExercisesController(context, env, progress, audit, access)
{
    protected override bool IsAdmin => true;

    // Views live with the instructor area; the Admin area has no copy of them.
    public override ViewResult View(string? viewName, object? model) =>
        base.View(viewName?.StartsWith('~') == true ? viewName
            : $"~/Areas/Instructor/Views/PracticalExercises/{viewName ?? ControllerContext.ActionDescriptor.ActionName}.cshtml", model);
}
