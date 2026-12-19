using System.Text;
using System.Text.Encodings.Web;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Registration, login/logout, profile, change password and forgot/reset password.</summary>
[Authorize]
public class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IAuditService audit,
    IAppEmailSender emailSender,
    IHostEnvironment environment) : Controller
{
    // ===================== Login / Logout =====================

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var current = await userManager.GetUserAsync(User);
            if (current is not null)
            {
                return await RedirectToDashboardAsync(current);
            }
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var login = model.UserNameOrEmail.Trim();
        var user = await FindByLoginAsync(login);
        if (user is null)
        {
            await audit.LogAsync(AuditActions.LoginFailed, login, "Unknown account", userName: login);
            return InvalidLogin(model);
        }

        var check = await signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);
        if (check.IsLockedOut)
        {
            await audit.LogAsync(AuditActions.LoginBlocked, user.UserName, "Account locked out",
                user.Id, user.UserName);
            return View("Lockout");
        }

        if (!check.Succeeded)
        {
            await audit.LogAsync(AuditActions.LoginFailed, user.UserName, "Wrong password", user.Id, user.UserName);
            return InvalidLogin(model);
        }

        // The password is correct: only now reveal that the account is deactivated.
        if (!user.IsActive)
        {
            await audit.LogAsync(AuditActions.LoginBlocked, user.UserName, "Account deactivated",
                user.Id, user.UserName);
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị ngừng kích hoạt. Vui lòng liên hệ quản trị viên.");
            model.Password = string.Empty;
            return View(model);
        }

        await signInManager.SignInAsync(user, isPersistent: model.RememberMe);
        user.LastLoginAt = DateTime.UtcNow;
        await userManager.UpdateAsync(user);
        await audit.LogAsync(AuditActions.LoginSuccess, user.UserName, userId: user.Id, userName: user.UserName);

        if (!string.IsNullOrEmpty(returnUrl) && returnUrl != "/" && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return await RedirectToDashboardAsync(user);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await audit.LogAsync(AuditActions.Logout, User.Identity?.Name);
        // A new security stamp makes every auth cookie issued before now invalid (the validator runs on each request),
        // so a copied or cached cookie cannot be replayed after logout.
        if (await userManager.GetUserAsync(User) is { } user)
        {
            await userManager.UpdateSecurityStampAsync(user);
        }
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    /// <summary>Sends the signed-in user to the dashboard that matches the role.</summary>
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            await signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        return await RedirectToDashboardAsync(user);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ===================== Registration (Learner only) =====================

    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Dashboard));
        }

        return View(new RegisterViewModel());
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            EmailConfirmed = true
        };

        var create = await userManager.CreateAsync(user, model.Password);
        if (!create.Succeeded)
        {
            OperationResult.FromIdentity(create).AddTo(ModelState, "UserName", "Email", "Password");
            return View(model);
        }

        // Public registration can only ever create a Learner - the role is never read from the request.
        var addRole = await userManager.AddToRoleAsync(user, AppRoles.Learner);
        if (!addRole.Succeeded)
        {
            await userManager.DeleteAsync(user);
            ModelState.AddModelError(string.Empty, "Không thể hoàn tất đăng ký. Vui lòng thử lại.");
            return View(model);
        }

        await audit.LogAsync(AuditActions.Register, user.UserName, userId: user.Id, userName: user.UserName);
        await signInManager.SignInAsync(user, isPersistent: false);
        TempData["Success"] = $"Chào mừng {user.FullName}! Tài khoản của bạn đã được tạo.";
        return RedirectToAction("Index", "Learner");
    }

    // ===================== Profile =====================

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return await ForceSignOutAsync();
        }

        return View(await BuildProfileAsync(user));
    }

    [HttpPost]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return await ForceSignOutAsync();
        }

        if (!ModelState.IsValid)
        {
            await FillProfileInfoAsync(model, user);
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();

        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            OperationResult.FromIdentity(update).AddTo(ModelState, "Email");
            await FillProfileInfoAsync(model, user);
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user); // refreshes the FullName claim in the cookie
        await audit.LogAsync(AuditActions.ProfileUpdated, user.UserName);
        TempData["Success"] = "Đã cập nhật hồ sơ.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return await ForceSignOutAsync();
        }

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var key = error.Code == "PasswordMismatch" ? nameof(model.CurrentPassword) : string.Empty;
                ModelState.AddModelError(key, error.Description);
            }

            return View(new ChangePasswordViewModel());
        }

        await signInManager.RefreshSignInAsync(user);
        await audit.LogAsync(AuditActions.PasswordChanged, user.UserName);
        TempData["Success"] = "Đã đổi mật khẩu.";
        return RedirectToAction(nameof(ChangePassword));
    }

    // ===================== Forgot / reset password =====================

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is not null && user.IsActive)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, code }, Request.Scheme)!;

            await emailSender.SendAsync(user.Email!, "Đặt lại mật khẩu",
                $"Bấm <a href=\"{HtmlEncoder.Default.Encode(link)}\">vào đây</a> để đặt lại mật khẩu.");
            await audit.LogAsync(AuditActions.PasswordResetRequested, user.UserName, userId: user.Id, userName: user.UserName);

            if (environment.IsDevelopment())
            {
                // No SMTP server in development: show the link on the confirmation page.
                TempData["DevResetLink"] = link;
            }
        }

        // Same answer whether or not the e-mail exists (prevents account enumeration).
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation() => View();

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string? email = null, string? code = null)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
        {
            return View("ResetPasswordInvalid");
        }

        return View(new ResetPasswordViewModel { Email = email, Token = code });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
        }
        catch (FormatException)
        {
            return View("ResetPasswordInvalid");
        }

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            return RedirectToAction(nameof(ResetPasswordConfirmation));
        }

        var result = await userManager.ResetPasswordAsync(user, token, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var key = error.Code.Contains("Password", StringComparison.OrdinalIgnoreCase)
                    ? nameof(model.Password)
                    : string.Empty;
                ModelState.AddModelError(key, error.Description);
            }

            return View(model);
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        await audit.LogAsync(AuditActions.PasswordReset, user.UserName, userId: user.Id, userName: user.UserName);
        return RedirectToAction(nameof(ResetPasswordConfirmation));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPasswordConfirmation() => View();

    // ===================== Helpers =====================

    private async Task<ApplicationUser?> FindByLoginAsync(string login)
    {
        var user = login.Contains('@')
            ? await userManager.FindByEmailAsync(login)
            : await userManager.FindByNameAsync(login);

        return user ?? await userManager.FindByNameAsync(login);
    }

    private IActionResult InvalidLogin(LoginViewModel model)
    {
        ModelState.AddModelError(string.Empty, "Tên đăng nhập/e-mail hoặc mật khẩu không đúng.");
        model.Password = string.Empty;
        return View(model);
    }

    private async Task<IActionResult> RedirectToDashboardAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);

        if (roles.Contains(AppRoles.Admin))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        if (roles.Contains(AppRoles.Instructor))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Instructor" });
        }

        return RedirectToAction("Index", "Learner", new { area = "" });
    }

    private async Task<IActionResult> ForceSignOutAsync()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    private async Task<ProfileViewModel> BuildProfileAsync(ApplicationUser user)
    {
        var model = new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber
        };

        await FillProfileInfoAsync(model, user);
        return model;
    }

    private async Task FillProfileInfoAsync(ProfileViewModel model, ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        model.UserName = user.UserName;
        model.Role = roles.FirstOrDefault();
        model.CreatedAt = user.CreatedAt;
        model.LastLoginAt = user.LastLoginAt;
    }
}