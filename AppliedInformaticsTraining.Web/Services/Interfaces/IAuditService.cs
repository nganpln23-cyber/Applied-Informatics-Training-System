using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.ViewModels.Admin;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Writes and reads the audit trail. Any member may call <see cref="LogAsync"/> (e.g. grading changes).</summary>
public interface IAuditService
{
    /// <summary>Records an event. The acting user and IP address are taken from the current request unless supplied.</summary>
    Task LogAsync(string action, string? target = null, string? details = null,
        string? userId = null, string? userName = null);

    Task<PaginatedList<AuditLog>> SearchAsync(AuditFilter filter, int pageSize = 15);
    Task<List<AuditLog>> GetRecentAsync(int count);
    Task<List<string>> GetActionsAsync();
}

/// <summary>Action names used in the audit log.</summary>
public static class AuditActions
{
    public const string Register = "Register";
    public const string LoginSuccess = "Login succeeded";
    public const string LoginFailed = "Login failed";
    public const string LoginBlocked = "Login blocked";
    public const string Logout = "Logout";
    public const string ProfileUpdated = "Profile updated";
    public const string PasswordChanged = "Password changed";
    public const string PasswordResetRequested = "Password reset requested";
    public const string PasswordReset = "Password reset";
    public const string UserCreated = "User created";
    public const string UserUpdated = "User updated";
    public const string UserRoleChanged = "User role changed";
    public const string UserActivated = "User activated";
    public const string UserDeactivated = "User deactivated";
    public const string UserUnlocked = "User unlocked";
    public const string UserPasswordReset = "User password reset (admin)";
    public const string ModuleCreated = "Module created";
    public const string ModuleUpdated = "Module updated";
    public const string ModuleStatusChanged = "Module status changed";
    public const string ModuleDeleted = "Module deleted";
    public const string TopicCreated = "Topic created";
    public const string TopicUpdated = "Topic updated";
    public const string TopicStatusChanged = "Topic status changed";
    public const string TopicDeleted = "Topic deleted";
}