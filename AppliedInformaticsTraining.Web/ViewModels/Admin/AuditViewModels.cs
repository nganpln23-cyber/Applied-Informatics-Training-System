using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.Admin;

public class AuditFilter
{
    public string? Search { get; set; }
    public string? Action { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int Page { get; set; } = 1;
}

public class AuditIndexViewModel
{
    public AuditFilter Filter { get; set; } = new();
    public PaginatedList<AuditLog> Logs { get; set; } = null!;
    public List<SelectListItem> ActionOptions { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public UserStats Users { get; set; } = new();
    public CatalogStats Catalog { get; set; } = new();
    public List<UserListItemViewModel> RecentUsers { get; set; } = new();
    public List<AuditLog> RecentLogs { get; set; } = new();
}