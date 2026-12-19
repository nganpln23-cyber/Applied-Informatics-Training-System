using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>Instructor home: own classes, timetable of the coming week, work to grade, exams to review, learners at risk.</summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class DashboardController(IInstructorDashboardService dashboard) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await dashboard.GetAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty, ct));
}
