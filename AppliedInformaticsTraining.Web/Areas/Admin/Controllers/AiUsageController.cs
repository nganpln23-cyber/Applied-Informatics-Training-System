using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Assistant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

/// <summary>AI usage log (Member 5): who used the assistant, tokens, fallbacks and rate-limit hits.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AiUsageController(IAssistantService assistant, IAiTextProvider provider, IOptions<AIOptions> options) : Controller
{
    public async Task<IActionResult> Index([FromQuery] AIUsageFilter filter, CancellationToken ct) =>
        View(new AIUsageIndexViewModel
        {
            Filter = filter,
            Summary = await assistant.GetUsageSummaryAsync(ct),
            Logs = await assistant.GetUsageAsync(filter, 20, ct),
            AiConfigured = assistant.IsConfigured,
            Model = $"{provider.Name} · {provider.Model}",
            MaxRequestsPerHour = options.Value.MaxRequestsPerHour
        });
}
