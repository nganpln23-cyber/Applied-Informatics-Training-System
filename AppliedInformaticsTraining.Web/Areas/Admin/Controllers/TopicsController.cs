using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class TopicsController(ITopicService topics) : Controller
{
    private static readonly string[] FormFields = ["ModuleId", "Name"];

    public async Task<IActionResult> Index(TopicFilter filter)
    {
        var model = new TopicIndexViewModel
        {
            Filter = filter,
            Topics = await topics.SearchAsync(filter),
            ModuleOptions = await topics.GetModuleOptionsAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? moduleId)
    {
        var model = new TopicFormViewModel
        {
            ModuleId = moduleId ?? 0,
            ModuleOptions = await topics.GetModuleOptionsAsync()
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(TopicFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.ModuleOptions = await topics.GetModuleOptionsAsync();
            return View(model);
        }

        var result = await topics.CreateAsync(model);
        if (!result.Succeeded)
        {
            result.AddTo(ModelState, FormFields);
            model.ModuleOptions = await topics.GetModuleOptionsAsync();
            return View(model);
        }

        TempData["Success"] = $"Topic '{model.Name}' was created.";
        return RedirectToAction(nameof(Index), new { moduleId = model.ModuleId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await topics.GetFormAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        model.ModuleOptions = await topics.GetModuleOptionsAsync();
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(TopicFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.ModuleOptions = await topics.GetModuleOptionsAsync();
            return View(model);
        }

        var result = await topics.UpdateAsync(model);
        if (!result.Succeeded)
        {
            result.AddTo(ModelState, FormFields);
            model.ModuleOptions = await topics.GetModuleOptionsAsync();
            return View(model);
        }

        TempData["Success"] = "Topic was saved.";
        return RedirectToAction(nameof(Index), new { moduleId = model.ModuleId });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id, bool active, string? returnUrl = null)
    {
        var result = await topics.SetActiveAsync(id, active);
        SetFlash(result, active ? "Topic was activated." : "Topic was deactivated.");
        return RedirectBack(returnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var model = await topics.GetFormAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        model.ModuleOptions = await topics.GetModuleOptionsAsync();
        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id, string? returnUrl = null)
    {
        var result = await topics.DeleteAsync(id);
        SetFlash(result, "Topic was deleted.");
        return RedirectBack(returnUrl);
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