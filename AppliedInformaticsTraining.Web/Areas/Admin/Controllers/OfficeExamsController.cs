using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>Admin: results of the exams done in Office.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class OfficeExamsController(IOfficeExamService exams, IWebHostEnvironment env) : OfficeExamResultsControllerBase(exams, env)
{
    protected override bool IsAdmin => true;
}
