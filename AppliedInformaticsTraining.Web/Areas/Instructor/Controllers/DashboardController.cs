using AppliedInformaticsTraining.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>
/// PLACEHOLDER landing page so that Instructors have somewhere to go after login.
/// The real instructor dashboard / analytics belong to other members and will replace this.
/// </summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class DashboardController : Controller
{
    public IActionResult Index() => View();
}