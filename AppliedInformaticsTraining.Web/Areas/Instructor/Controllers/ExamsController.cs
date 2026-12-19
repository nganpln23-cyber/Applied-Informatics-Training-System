using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>
/// Instructor: exams they created or were assigned to prepare (draft → submit for review), and exams an Admin
/// delegated them to review. Instructors never publish; that is an Admin step (Member 3).
/// </summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class ExamsController(IExamManagementService service, IWebHostEnvironment env) : ExamManagementControllerBase(service, env)
{
    protected override bool IsAdmin => false;
}
