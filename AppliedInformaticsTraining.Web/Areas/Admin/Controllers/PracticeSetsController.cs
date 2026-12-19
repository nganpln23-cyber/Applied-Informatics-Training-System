using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>Admin: every practice set, assignable to any class.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class PracticeSetsController(IPracticeSetService sets) : PracticeSetsControllerBase(sets)
{
    protected override bool IsAdmin => true;
}
