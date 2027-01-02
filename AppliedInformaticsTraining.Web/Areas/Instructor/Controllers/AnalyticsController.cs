using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Analytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>
/// Class analytics (Member 5): pass rate, topic mastery, question difficulty/discrimination, at-risk learners.
/// Scoped to learners of the instructor's own classes (B2: an instructor only sees their classes).
/// </summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class AnalyticsController(IAnalyticsService analytics) : Controller
{
    private AnalyticsFilter Scoped(AnalyticsFilter filter)
    {
        filter.ScopeInstructorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "-";
        return filter;
    }

    public async Task<IActionResult> Index([FromQuery] AnalyticsFilter filter, CancellationToken ct) =>
        View(await analytics.GetAnalyticsAsync(Scoped(filter), ct));

    public async Task<IActionResult> ExportExcel([FromQuery] AnalyticsFilter filter, CancellationToken ct = default)
    {
        var (name, content) = await analytics.ExportExcelAsync(Scoped(filter), ct);
        return File(content, ExcelTables.ContentType, name);
    }

    public async Task<IActionResult> Export([FromQuery] AnalyticsFilter filter, string report = "topics", CancellationToken ct = default)
    {
        var (name, content) = await analytics.ExportCsvAsync(Scoped(filter), report, ct);
        return File(content, "text/csv", name);
    }
}
