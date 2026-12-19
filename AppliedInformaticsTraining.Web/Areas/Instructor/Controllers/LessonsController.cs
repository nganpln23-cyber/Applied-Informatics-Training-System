using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>Instructor: theory lessons (slides with text and illustrations). Edits only their own lessons.</summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class LessonsController(ILessonService lessons) : LessonsManageControllerBase(lessons)
{
    protected override bool IsAdmin => false;
}
