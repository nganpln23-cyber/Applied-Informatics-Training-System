using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.ViewComponents;

/// <summary>
/// Weekly timetable shown inside the class pages of learners and instructors. The week, the view and the class filter
/// come from the query string of the hosting page (week, view, classId), so it needs no page of its own.
/// </summary>
public class TimetableViewComponent(ITimetableService timetable) : ViewComponent
{
    /// <param name="classId">Set on the page of one class: only that class, without the class filter.</param>
    public async Task<IViewComponentResult> InvokeAsync(int? classId = null)
    {
        var query = Request.Query;
        DateTime? week = DateTime.TryParseExact(query["week"], "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : null;
        int? filter = classId ?? (int.TryParse(query["classId"], out var id) ? id : null);
        return View(await timetable.GetAsync(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier)!,
            UserClaimsPrincipal.IsInRole(AppRoles.Instructor), week, filter, query["view"] == "list", classId is not null, HttpContext.RequestAborted));
    }
}
