using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class UsersController(
    IUserManagementService users,
    UserManager<ApplicationUser> userManager) : Controller
{
    private static readonly string[] CreateFields = ["UserName", "Email", "Password", "Role", "IsActive"];
    private static readonly string[] EditFields = ["Email", "Role", "IsActive"];

    public async Task<IActionResult> Index(UserFilter filter)
    {
        var model = new UserIndexViewModel
        {
            Filter = filter,
            Users = await users.SearchAsync(filter)
        };

        return View(model);
    }

    public async Task<IActionResult> Details(string id)
    {
        var model = await users.GetForEditAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new UserCreateViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(UserCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await users.CreateAsync(model);
        if (!result.Succeeded)
        {
            result.AddTo(ModelState, CreateFields);
            return View(model);
        }

        TempData["Success"] = $"Đã tạo người dùng '{model.UserName}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var model = await users.GetForEditAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(UserEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await ReloadEditAsync(model);
        }

        var result = await users.UpdateAsync(model, userManager.GetUserId(User)!);
        if (!result.Succeeded)
        {
            result.AddTo(ModelState, EditFields);
            return await ReloadEditAsync(model);
        }

        TempData["Success"] = "Đã lưu thông tin người dùng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(string id, bool active, string? returnUrl = null)
    {
        var result = await users.SetActiveAsync(id, active, userManager.GetUserId(User)!);
        SetFlash(result, active ? "Đã kích hoạt người dùng." : "Đã ngừng kích hoạt người dùng.");
        return RedirectBack(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Unlock(string id, string? returnUrl = null)
    {
        var result = await users.UnlockAsync(id);
        SetFlash(result, "Đã mở khoá người dùng.");
        return RedirectBack(returnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var user = await users.GetForEditAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        return View(new AdminResetPasswordViewModel { Id = user.Id, UserName = user.UserName });
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(AdminResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await users.ResetPasswordAsync(model);
        if (!result.Succeeded)
        {
            result.AddTo(ModelState, "Password");
            return View(model);
        }

        TempData["Success"] = $"Đã đặt lại mật khẩu của '{model.UserName}'.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- helpers ----------

    private async Task<IActionResult> ReloadEditAsync(UserEditViewModel model)
    {
        var fresh = await users.GetForEditAsync(model.Id);
        if (fresh is null)
        {
            return NotFound();
        }

        model.UserName = fresh.UserName;
        model.CreatedAt = fresh.CreatedAt;
        model.LastLoginAt = fresh.LastLoginAt;
        model.IsLockedOut = fresh.IsLockedOut;
        return View(model);
    }

    private void SetFlash(OperationResult result, string successMessage)
    {
        if (result.Succeeded)
        {
            TempData["Success"] = successMessage;
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Message));
        }
    }

    private IActionResult RedirectBack(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
}