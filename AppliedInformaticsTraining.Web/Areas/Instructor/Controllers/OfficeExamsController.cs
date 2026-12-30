using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>Instructor: results of the exams done in Office.</summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class OfficeExamsController(IOfficeExamService exams, IWebHostEnvironment env) : OfficeExamResultsControllerBase(exams, env)
{
    protected override bool IsAdmin => false;
}
