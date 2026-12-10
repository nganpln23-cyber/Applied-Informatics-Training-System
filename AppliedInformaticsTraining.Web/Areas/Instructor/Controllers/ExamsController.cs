using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>Instructor: create and manage own exams, view their learners' attempts (Member 3).</summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class ExamsController(IExamManagementService service) : ExamManagementControllerBase(service)
{
    protected override bool IsAdmin => false;
}
