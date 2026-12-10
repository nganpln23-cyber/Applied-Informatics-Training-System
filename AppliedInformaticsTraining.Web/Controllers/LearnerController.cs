using AppliedInformaticsTraining.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>
/// PLACEHOLDER landing page so that Learners have somewhere to go after login.
/// The real learner dashboard belongs to Member 5 and will replace this action and its view.
/// </summary>
[Authorize(Roles = AppRoles.Learner)]
public class LearnerController : Controller
{
    public IActionResult Index() => View();
}