using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Learner dashboard (Member 5). A learner only ever sees their own data: the id comes from the sign-in cookie.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class LearnerController(IProgressService progress, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = await progress.GetDashboardAsync(users.GetUserId(User)!, ct);
        return View(model);
    }
}
