using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class UserManagementService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuditService audit,
    ILogger<UserManagementService> logger) : IUserManagementService
{
    private const string LastAdminMessage = "Không thể gỡ hoặc ngừng kích hoạt quản trị viên cuối cùng đang hoạt động.";

    // ---------- Queries ----------

    public async Task<PaginatedList<UserListItemViewModel>> SearchAsync(UserFilter filter, int pageSize = 10)
    {
        IQueryable<ApplicationUser> query = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(u =>
                (u.UserName != null && u.UserName.Contains(s)) ||
                (u.Email != null && u.Email.Contains(s)) ||
                u.FullName.Contains(s));
        }

        if (AppRoles.IsValid(filter.Role))
        {
            var roleId = await db.Roles.Where(r => r.Name == filter.Role).Select(r => r.Id).FirstOrDefaultAsync();
            query = query.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        if (filter.Status == "active")
        {
            query = query.Where(u => u.IsActive);
        }
        else if (filter.Status == "inactive")
        {
            query = query.Where(u => !u.IsActive);
        }

        query = filter.Sort switch
        {
            "name" => query.OrderBy(u => u.FullName),
            "name_desc" => query.OrderByDescending(u => u.FullName),
            "username" => query.OrderBy(u => u.UserName),
            "created" => query.OrderBy(u => u.CreatedAt),
            "lastlogin" => query.OrderByDescending(u => u.LastLoginAt),
            _ => query.OrderByDescending(u => u.CreatedAt)
        };

        var page = await PaginatedList<ApplicationUser>.CreateAsync(query, filter.Page, pageSize);
        var roles = await GetRolesByUserAsync(page.Items.Select(u => u.Id).ToList());
        return page.Map(u => ToListItem(u, roles));
    }

    public async Task<List<UserListItemViewModel>> GetRecentAsync(int count)
    {
        var users = await db.Users.AsNoTracking().OrderByDescending(u => u.CreatedAt).Take(count).ToListAsync();
        var roles = await GetRolesByUserAsync(users.Select(u => u.Id).ToList());
        return users.Select(u => ToListItem(u, roles)).ToList();
    }

    public async Task<UserStats> GetStatsAsync()
    {
        var since = DateTime.UtcNow.AddDays(-7);
        var total = await db.Users.CountAsync();
        var active = await db.Users.CountAsync(u => u.IsActive);
        var recent = await db.Users.CountAsync(u => u.CreatedAt >= since);

        var perRole = await (from ur in db.UserRoles
                             join r in db.Roles on ur.RoleId equals r.Id
                             group ur by r.Name into g
                             select new { Role = g.Key, Count = g.Count() }).ToListAsync();

        int CountOf(string role) => perRole.FirstOrDefault(x => x.Role == role)?.Count ?? 0;

        return new UserStats
        {
            Total = total,
            Active = active,
            Inactive = total - active,
            NewLast7Days = recent,
            Admins = CountOf(AppRoles.Admin),
            Instructors = CountOf(AppRoles.Instructor),
            Learners = CountOf(AppRoles.Learner)
        };
    }

    public async Task<UserEditViewModel?> GetForEditAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return new UserEditViewModel
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Role = PrimaryRole(roles),
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            IsLockedOut = await userManager.IsLockedOutAsync(user)
        };
    }

    // ---------- Safe public commands: any unexpected failure (e.g. database down) becomes a friendly error ----------

    public Task<OperationResult> CreateAsync(UserCreateViewModel model) =>
        SafeAsync(() => CreateCoreAsync(model), "create user");

    public Task<OperationResult> UpdateAsync(UserEditViewModel model, string currentAdminId) =>
        SafeAsync(() => UpdateCoreAsync(model, currentAdminId), "update user");

    public Task<OperationResult> SetActiveAsync(string id, bool active, string currentAdminId) =>
        SafeAsync(() => SetActiveCoreAsync(id, active, currentAdminId), "change user status");

    public Task<OperationResult> UnlockAsync(string id) =>
        SafeAsync(() => UnlockCoreAsync(id), "unlock user");

    public Task<OperationResult> ResetPasswordAsync(AdminResetPasswordViewModel model) =>
        SafeAsync(() => ResetPasswordCoreAsync(model), "reset password");

    private async Task<OperationResult> SafeAsync(Func<Task<OperationResult>> action, string what)
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException)
        {
            throw; // the request was aborted by the client - not an error
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while trying to {Action}.", what);
            return OperationResult.Fail("Hệ thống đang bận hoặc tạm thời không khả dụng. Vui lòng thử lại sau ít phút.");
        }
    }

    // ---------- Commands (implementation) ----------

    private async Task<OperationResult> CreateCoreAsync(UserCreateViewModel model)
    {
        if (!AppRoles.IsValid(model.Role))
        {
            return OperationResult.Fail("Role", "Vui lòng chọn vai trò hợp lệ.");
        }

        var user = new ApplicationUser
        {
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            IsActive = model.IsActive,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var create = await userManager.CreateAsync(user, model.Password);
        if (!create.Succeeded)
        {
            return OperationResult.FromIdentity(create);
        }

        var addRole = await userManager.AddToRoleAsync(user, model.Role);
        if (!addRole.Succeeded)
        {
            // Do not leave a role-less account behind.
            await userManager.DeleteAsync(user);
            return OperationResult.FromIdentity(addRole);
        }

        await audit.LogAsync(AuditActions.UserCreated, user.UserName, $"Role: {model.Role}");
        return OperationResult.Ok();
    }

    private async Task<OperationResult> UpdateCoreAsync(UserEditViewModel model, string currentAdminId)
    {
        if (!AppRoles.IsValid(model.Role))
        {
            return OperationResult.Fail("Role", "Vui lòng chọn vai trò hợp lệ.");
        }

        var user = await userManager.FindByIdAsync(model.Id);
        if (user is null)
        {
            return OperationResult.Fail("Người dùng không còn tồn tại.");
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var oldRole = PrimaryRole(currentRoles);
        var roleChanged = oldRole != model.Role;
        var statusChanged = user.IsActive != model.IsActive;

        if (statusChanged && !model.IsActive && user.Id == currentAdminId)
        {
            return OperationResult.Fail("IsActive", "Bạn không thể tự ngừng kích hoạt tài khoản của mình.");
        }

        // Never let the system end up without an active administrator.
        var losesAdmin = currentRoles.Contains(AppRoles.Admin) && user.IsActive
                         && (model.Role != AppRoles.Admin || !model.IsActive);
        if (losesAdmin && !await HasAnotherActiveAdminAsync(user.Id))
        {
            return OperationResult.Fail(LastAdminMessage);
        }

        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        user.IsActive = model.IsActive;

        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            return OperationResult.FromIdentity(update);
        }

        if (roleChanged)
        {
            var remove = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!remove.Succeeded)
            {
                return OperationResult.FromIdentity(remove);
            }

            var add = await userManager.AddToRoleAsync(user, model.Role);
            if (!add.Succeeded)
            {
                return OperationResult.FromIdentity(add);
            }
        }

        if (roleChanged || statusChanged)
        {
            // Forces the user to sign in again so the new role / status takes effect immediately.
            await userManager.UpdateSecurityStampAsync(user);
        }

        await audit.LogAsync(AuditActions.UserUpdated, user.UserName);
        if (roleChanged)
        {
            await audit.LogAsync(AuditActions.UserRoleChanged, user.UserName, $"{oldRole} -> {model.Role}");
        }

        if (statusChanged)
        {
            await audit.LogAsync(model.IsActive ? AuditActions.UserActivated : AuditActions.UserDeactivated, user.UserName);
        }

        return OperationResult.Ok();
    }

    private async Task<OperationResult> SetActiveCoreAsync(string id, bool active, string currentAdminId)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return OperationResult.Fail("Người dùng không còn tồn tại.");
        }

        if (user.IsActive == active)
        {
            return OperationResult.Ok();
        }

        if (!active)
        {
            if (user.Id == currentAdminId)
            {
                return OperationResult.Fail("Bạn không thể tự ngừng kích hoạt tài khoản của mình.");
            }

            if (await userManager.IsInRoleAsync(user, AppRoles.Admin) && !await HasAnotherActiveAdminAsync(user.Id))
            {
                return OperationResult.Fail(LastAdminMessage);
            }
        }

        user.IsActive = active;
        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            return OperationResult.FromIdentity(update);
        }

        await userManager.UpdateSecurityStampAsync(user);
        await audit.LogAsync(active ? AuditActions.UserActivated : AuditActions.UserDeactivated, user.UserName);
        return OperationResult.Ok();
    }

    private async Task<OperationResult> UnlockCoreAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return OperationResult.Fail("Người dùng không còn tồn tại.");
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        await audit.LogAsync(AuditActions.UserUnlocked, user.UserName);
        return OperationResult.Ok();
    }

    private async Task<OperationResult> ResetPasswordCoreAsync(AdminResetPasswordViewModel model)
    {
        var user = await userManager.FindByIdAsync(model.Id);
        if (user is null)
        {
            return OperationResult.Fail("Người dùng không còn tồn tại.");
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, model.Password);
        if (!result.Succeeded)
        {
            return OperationResult.FromIdentity(result);
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        await audit.LogAsync(AuditActions.UserPasswordReset, user.UserName);
        return OperationResult.Ok();
    }

    // ---------- Helpers ----------

    private async Task<bool> HasAnotherActiveAdminAsync(string excludedUserId)
    {
        var admins = await userManager.GetUsersInRoleAsync(AppRoles.Admin);
        return admins.Any(a => a.IsActive && a.Id != excludedUserId);
    }

    private async Task<Dictionary<string, string>> GetRolesByUserAsync(List<string> userIds)
    {
        var rows = await (from ur in db.UserRoles
                          join r in db.Roles on ur.RoleId equals r.Id
                          where userIds.Contains(ur.UserId)
                          select new { ur.UserId, RoleName = r.Name }).ToListAsync();

        return rows
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => PrimaryRole(g.Select(x => x.RoleName ?? string.Empty).ToList()));
    }

    /// <summary>Each account has exactly one role; if data is inconsistent the highest privilege wins.</summary>
    private static string PrimaryRole(IEnumerable<string> roles)
    {
        var set = roles.ToHashSet();
        if (set.Contains(AppRoles.Admin)) return AppRoles.Admin;
        if (set.Contains(AppRoles.Instructor)) return AppRoles.Instructor;
        if (set.Contains(AppRoles.Learner)) return AppRoles.Learner;
        return string.Empty;
    }

    private static UserListItemViewModel ToListItem(ApplicationUser u, Dictionary<string, string> roles) => new()
    {
        Id = u.Id,
        UserName = u.UserName ?? string.Empty,
        FullName = u.FullName,
        Email = u.Email,
        Role = roles.GetValueOrDefault(u.Id, string.Empty),
        IsActive = u.IsActive,
        IsLockedOut = u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTimeOffset.UtcNow,
        CreatedAt = u.CreatedAt,
        LastLoginAt = u.LastLoginAt
    };
}