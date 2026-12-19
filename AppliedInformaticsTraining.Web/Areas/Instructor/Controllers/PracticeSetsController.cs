using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>Instructor: shared bank and sets; assigns only to classes they teach, edits only their own sets.</summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class PracticeSetsController(IPracticeSetService sets) : PracticeSetsControllerBase(sets)
{
    protected override bool IsAdmin => false;
}
