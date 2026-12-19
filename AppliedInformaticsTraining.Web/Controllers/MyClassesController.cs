using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Learner: classes they are enrolled in, with timetable and lock state. Removed enrollments are not shown.</summary>
[Authorize(Roles = AppRoles.Learner)]
public class MyClassesController(IClassService classes, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await classes.GetLearnerClassesAsync(users.GetUserId(User)!, ct));

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await classes.GetLearnerClassAsync(id, users.GetUserId(User)!, ct);
        return model is null ? NotFound() : View(model);
    }
}
