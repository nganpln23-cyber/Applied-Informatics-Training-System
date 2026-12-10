using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;

namespace AppliedInformaticsTraining.Web.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập hoặc e-mail.")]
    [StringLength(ValidationRules.EmailMax)]
    [Display(Name = "Tên đăng nhập hoặc e-mail")]
    public string UserNameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Ghi nhớ đăng nhập")]
    public bool RememberMe { get; set; }
}

/// <summary>Public registration. There is deliberately no Role property: new accounts are always Learners.</summary>
public class RegisterViewModel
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

    [Required, DataType(DataType.Password)]
    [StringLength(ValidationRules.PasswordMax, MinimumLength = ValidationRules.PasswordMin)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ProfileViewModel
{
    // Read-only information (reloaded from the database on every request).
    // (nullable on purpose: they are not posted by the form, so they must not be implicitly required)
    public string? UserName { get; set; }
    public string? Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(ValidationRules.EmailMax)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    [Display(Name = "Số điện thoại")]
    public string? PhoneNumber { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [StringLength(ValidationRules.PasswordMax, MinimumLength = ValidationRules.PasswordMin)]
    [Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu mới và mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu mới")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ForgotPasswordViewModel
{
    [Required, EmailAddress, StringLength(ValidationRules.EmailMax)]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [StringLength(ValidationRules.PasswordMax, MinimumLength = ValidationRules.PasswordMin)]
    [Display(Name = "Mật khẩu mới")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu mới")]
    public string ConfirmPassword { get; set; } = string.Empty;
}