using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController(
    IUserManagementService users,
    IModuleService modules,
    IAuditService audit) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            Users = await users.GetStatsAsync(),
            Catalog = await modules.GetStatsAsync(),
            RecentUsers = await users.GetRecentAsync(5),
            RecentLogs = await audit.GetRecentAsync(8)
        };

        return View(model);
    }
}