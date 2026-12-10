using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Application account. Roles (Admin / Instructor / Learner) are assigned through ASP.NET Core Identity.</summary>
public class ApplicationUser : IdentityUser
{
    [PersonalData]
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }

    /// <summary>Deactivated users cannot sign in; their data is kept for history.</summary>
    public bool IsActive { get; set; } = true;
}