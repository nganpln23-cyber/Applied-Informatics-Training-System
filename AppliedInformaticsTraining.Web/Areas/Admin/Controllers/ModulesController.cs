using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ModulesController(IModuleService modules) : Controller
{
    private static readonly string[] FormFields = ["Name"];

    public async Task<IActionResult> Index(ModuleFilter filter)
    {
        var model = new ModuleIndexViewModel
        {
            Filter = filter,
            Modules = await modules.SearchAsync(filter)
        };

        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await modules.GetDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new ModuleFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(ModuleFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await modules.CreateAsync(model);
        if (!result.Succeeded)
        {
            result.AddTo(ModelState, FormFields);
            return View(model);
        }

        TempData["Success"] = $"Module '{model.Name}' was created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await modules.GetFormAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ModuleFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await modules.UpdateAsync(model);
        if (!result.Succeeded)
        {
            result.AddTo(ModelState, FormFields);
            return View(model);
        }

        TempData["Success"] = "Module was saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id, bool active)
    {
        var result = await modules.SetActiveAsync(id, active);
        if (result.Succeeded)
        {
            TempData["Success"] = active ? "Module was activated." : "Module was deactivated.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Message));
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var model = await modules.GetDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await modules.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Module was deleted.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Message));
        }

        return RedirectToAction(nameof(Index));
    }
}