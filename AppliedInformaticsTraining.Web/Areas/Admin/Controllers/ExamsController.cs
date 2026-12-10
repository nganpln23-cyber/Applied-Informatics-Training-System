using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>Administrator: configure every exam and view all attempts (Member 3).</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ExamsController(IExamManagementService service) : ExamManagementControllerBase(service)
{
    protected override bool IsAdmin => true;
}
