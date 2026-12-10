using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class AuditService(
    ApplicationDbContext db,
    IHttpContextAccessor httpContextAccessor,
    ILogger<AuditService> logger) : IAuditService
{
    public async Task LogAsync(string action, string? target = null, string? details = null,
        string? userId = null, string? userName = null)
    {
        try
        {
            var http = httpContextAccessor.HttpContext;
            var principal = http?.User;

            if (userId is null && principal?.Identity?.IsAuthenticated == true)
            {
                userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            }

            if (userName is null && principal?.Identity?.IsAuthenticated == true)
            {
                userName = principal.Identity?.Name;
            }

            db.AuditLogs.Add(new AuditLog
            {
                CreatedAt = DateTime.UtcNow,
                UserId = Truncate(userId, 450),
                UserName = Truncate(userName, 256),
                Action = Truncate(action, 100) ?? string.Empty,
                Target = Truncate(target, 256),
                Details = Truncate(details, 1000),
                IpAddress = Truncate(http?.Connection.RemoteIpAddress?.ToString(), 64)
            });

            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // An audit failure must never break the user's action.
            logger.LogError(ex, "Could not write audit log entry '{Action}'.", action);
        }
    }

    public async Task<PaginatedList<AuditLog>> SearchAsync(AuditFilter filter, int pageSize = 15)
    {
        IQueryable<AuditLog> query = db.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(a =>
                (a.UserName != null && a.UserName.Contains(s)) ||
                (a.Target != null && a.Target.Contains(s)) ||
                (a.Details != null && a.Details.Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Action))
        {
            query = query.Where(a => a.Action == filter.Action);
        }

        if (filter.From.HasValue)
        {
            var from = filter.From.Value.Date;
            query = query.Where(a => a.CreatedAt >= from);
        }

        if (filter.To.HasValue)
        {
            var toExclusive = filter.To.Value.Date.AddDays(1);
            query = query.Where(a => a.CreatedAt < toExclusive);
        }

        return await PaginatedList<AuditLog>.CreateAsync(query.OrderByDescending(a => a.Id), filter.Page, pageSize);
    }

    public Task<List<AuditLog>> GetRecentAsync(int count) =>
        db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Id).Take(count).ToListAsync();

    public Task<List<string>> GetActionsAsync() =>
        db.AuditLogs.AsNoTracking().Select(a => a.Action).Distinct().OrderBy(a => a).ToListAsync();

    private static string? Truncate(string? value, int max) =>
        value is null ? null : value.Length <= max ? value : value[..max];
}