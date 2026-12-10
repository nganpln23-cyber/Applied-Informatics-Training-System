using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Analytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>Class analytics (Member 5): pass rate, topic mastery, question difficulty/discrimination, at-risk learners.</summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class AnalyticsController(IAnalyticsService analytics) : Controller
{
    public async Task<IActionResult> Index([FromQuery] AnalyticsFilter filter, CancellationToken ct) =>
        View(await analytics.GetAnalyticsAsync(filter, ct));

    public async Task<IActionResult> Export([FromQuery] AnalyticsFilter filter, string report = "topics", CancellationToken ct = default)
    {
        var (name, content) = await analytics.ExportCsvAsync(filter, report, ct);
        return File(content, "text/csv", name);
    }
}
