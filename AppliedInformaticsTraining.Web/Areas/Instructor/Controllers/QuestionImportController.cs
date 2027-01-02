using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class QuestionImportController(IQuestionExchangeService exchange) : QuestionImportControllerBase(exchange)
{
    protected override bool IsAdmin => false;
}
