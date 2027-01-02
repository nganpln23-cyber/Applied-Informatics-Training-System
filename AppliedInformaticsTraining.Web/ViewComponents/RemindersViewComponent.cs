using System.Security.Claims;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Study;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.ViewComponents;

/// <summary>Learner reminders (A06): the bell in the top bar ("Default") and the box on the dashboard ("Panel").</summary>
public class RemindersViewComponent(IStudyPlanService plans) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(bool panel = false)
    {
        // Both are on the dashboard: read the data once per request.
        if (HttpContext.Items["Reminders"] is not IReadOnlyList<ReminderViewModel> items)
        {
            items = await plans.GetRemindersAsync(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", HttpContext.RequestAborted);
            HttpContext.Items["Reminders"] = items;
        }
        return View(panel ? "Panel" : "Default", items);
    }
}
