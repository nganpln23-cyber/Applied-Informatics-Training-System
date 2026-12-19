using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>Admin: every review game, and the quick quiz ranking of every class.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class StudyGamesController(IStudyGameService games, IQuickQuizService quiz) : StudyGamesManageControllerBase(games, quiz)
{
    protected override bool IsAdmin => true;
}
