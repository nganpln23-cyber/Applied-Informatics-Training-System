using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>
/// Protects every controller inside the Admin and Instructor Areas automatically, so that a teammate who
/// forgets [Authorize] on a new controller cannot accidentally expose it.
/// </summary>
public class AreaAuthorizationConvention : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            if (!controller.RouteValues.TryGetValue("area", out var area) || string.IsNullOrEmpty(area))
            {
                continue;
            }

            if (string.Equals(area, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                controller.Filters.Add(new AuthorizeFilter(AppPolicies.AdminArea));
            }
            else if (string.Equals(area, "Instructor", StringComparison.OrdinalIgnoreCase))
            {
                controller.Filters.Add(new AuthorizeFilter(AppPolicies.InstructorArea));
            }
        }
    }
}