using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>Admin: theory lessons (slides with text and illustrations). Edits every lesson.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class LessonsController(ILessonService lessons) : LessonsManageControllerBase(lessons)
{
    protected override bool IsAdmin => true;
}
