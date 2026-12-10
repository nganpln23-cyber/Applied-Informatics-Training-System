using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AuditLogsController(IAuditService audit) : Controller
{
    public async Task<IActionResult> Index(AuditFilter filter)
    {
        var actions = await audit.GetActionsAsync();
        var model = new AuditIndexViewModel
        {
            Filter = filter,
            Logs = await audit.SearchAsync(filter),
            ActionOptions = actions.Select(a => new SelectListItem { Value = a, Text = ViText.AuditAction(a) }).ToList()
        };

        return View(model);
    }
}