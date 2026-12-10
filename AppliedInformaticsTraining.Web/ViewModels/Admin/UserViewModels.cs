using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;

namespace AppliedInformaticsTraining.Web.ViewModels.Admin;

public class UserFilter
{
    public string? Search { get; set; }
    public string? Role { get; set; }

    /// <summary>"active", "inactive" or empty for all.</summary>
    public string? Status { get; set; }

    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
}

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsLockedOut { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class UserIndexViewModel
{
    public UserFilter Filter { get; set; } = new();
    public PaginatedList<UserListItemViewModel> Users { get; set; } = null!;
}

public class UserStats
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Inactive { get; set; }
    public int Admins { get; set; }
    public int Instructors { get; set; }
    public int Learners { get; set; }
    public int NewLast7Days { get; set; }
}

public class UserCreateViewModel
{
    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(ValidationRules.UserNameMax, MinimumLength = ValidationRules.UserNameMin)]
    [RegularExpression(ValidationRules.UserNamePattern, ErrorMessage = ValidationRules.UserNameMessage)]
    [Display(Name = "Tên đăng nhập")]
    public string UserName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(ValidationRules.EmailMax)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = AppRoles.Learner;

    [Display(Name = "Tài khoản đang hoạt động")]
    public bool IsActive { get; set; } = true;

    [Required, DataType(DataType.Password)]
    [StringLength(ValidationRules.PasswordMax, MinimumLength = ValidationRules.PasswordMin)]
    [Display(Name = "Mật khẩu tạm")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UserEditViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    /// <summary>Display only: user names are not changed after creation (nullable: not posted by the form).</summary>
    public string? UserName { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(ValidationRules.EmailMax)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    [Display(Name = "Số điện thoại")]
    public string? PhoneNumber { get; set; }

    [Required]
    public string Role { get; set; } = AppRoles.Learner;

    [Display(Name = "Tài khoản đang hoạt động")]
    public bool IsActive { get; set; } = true;

    // Read-only information shown on the page.
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsLockedOut { get; set; }
}

public class AdminResetPasswordViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    public string? UserName { get; set; }

    [Required, DataType(DataType.Password)]
    [StringLength(ValidationRules.PasswordMax, MinimumLength = ValidationRules.PasswordMin)]
    [Display(Name = "Mật khẩu mới")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu mới")]
    public string ConfirmPassword { get; set; } = string.Empty;
}