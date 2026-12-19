using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>Instructor: review games (edits only their own) and the quick quiz ranking of their classes.</summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class StudyGamesController(IStudyGameService games, IQuickQuizService quiz) : StudyGamesManageControllerBase(games, quiz)
{
    protected override bool IsAdmin => false;
}
