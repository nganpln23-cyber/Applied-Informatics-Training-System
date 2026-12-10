using System.Security.Claims;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Questions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

[Area("Instructor")]
[Authorize(Roles = "Instructor")]
public class QuestionsController(
    ApplicationDbContext dbContext,
    IQuestionBankService questionBankService,
    IQuestionImageService imageService) : Controller
{
    public async Task<IActionResult> Index(QuestionFilterVm filter, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var paged = await questionBankService.GetPagedQuestionsAsync(
            filter,
            currentUserId: userId,
            onlyOwnedByUser: true,
            cancellationToken);

        await PopulateFilterDropdownsAsync(filter.ModuleId, filter.TopicId, cancellationToken);
        ViewData["Filter"] = filter;
        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateFormDropdownsAsync(null, cancellationToken);
        return View(new QuestionFormVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionFormVm model, CancellationToken cancellationToken)
    {
        if (model.ImageFile is not null)
        {
            var upload = await imageService.SaveQuestionImageAsync(model.ImageFile, cancellationToken);
            if (!upload.Succeeded)
            {
                ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Invalid image.");
            }
            else
            {
                model.ExistingImagePath = upload.RelativePath;
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateFormDropdownsAsync(model.TopicId, cancellationToken);
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await questionBankService.CreateAsync(model, userId, cancellationToken);
        if (!result.Succeeded)
        {
            imageService.DeleteQuestionImage(model.ExistingImagePath);
            result.AddTo(ModelState, nameof(model.TopicId), nameof(model.Content), nameof(model.IsPublished));
            await PopulateFormDropdownsAsync(model.TopicId, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "Question created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var vm = await questionBankService.GetForEditAsync(id, userId, isAdmin: false, cancellationToken);
        if (vm is null)
        {
            return NotFound();
        }

        await PopulateFormDropdownsAsync(vm.TopicId, cancellationToken);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, QuestionFormVm model, CancellationToken cancellationToken)
    {
        if (id != model.QuestionId)
        {
            return BadRequest();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var currentVm = await questionBankService.GetForEditAsync(id, userId, isAdmin: false, cancellationToken);
        if (currentVm is null)
        {
            return NotFound();
        }

        string? newUploadedPath = null;
        if (model.ImageFile is not null)
        {
            var upload = await imageService.SaveQuestionImageAsync(model.ImageFile, cancellationToken);
            if (!upload.Succeeded)
            {
                ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Invalid image.");
            }
            else
            {
                newUploadedPath = upload.RelativePath;
                model.ExistingImagePath = newUploadedPath;
                model.RemoveImage = false;
            }
        }
        else if (model.RemoveImage)
        {
            model.ExistingImagePath = null;
        }
        else
        {
            model.ExistingImagePath = currentVm.ExistingImagePath;
        }

        if (!ModelState.IsValid)
        {
            imageService.DeleteQuestionImage(newUploadedPath);
            await PopulateFormDropdownsAsync(model.TopicId, cancellationToken);
            return View(model);
        }

        var result = await questionBankService.UpdateAsync(model, userId, isAdmin: false, cancellationToken);
        if (!result.Succeeded)
        {
            imageService.DeleteQuestionImage(newUploadedPath);
            result.AddTo(ModelState, nameof(model.TopicId), nameof(model.Content), nameof(model.IsPublished));
            await PopulateFormDropdownsAsync(model.TopicId, cancellationToken);
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(newUploadedPath) && currentVm.ExistingImagePath != newUploadedPath)
        {
            imageService.DeleteQuestionImage(currentVm.ExistingImagePath);
        }
        else if (model.RemoveImage && !string.IsNullOrWhiteSpace(currentVm.ExistingImagePath))
        {
            imageService.DeleteQuestionImage(currentVm.ExistingImagePath);
        }

        TempData["SuccessMessage"] = "Question updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublish(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await questionBankService.TogglePublishAsync(id, userId, isAdmin: false, cancellationToken);
        var errorMessage = result.Errors.FirstOrDefault()?.Message ?? "Unable to update status.";

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Publish status updated." : errorMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var existing = await questionBankService.GetForEditAsync(id, userId, isAdmin: false, cancellationToken);
        var result = await questionBankService.DeleteAsync(id, userId, isAdmin: false, cancellationToken);

        if (result.Succeeded)
        {
            imageService.DeleteQuestionImage(existing?.ExistingImagePath);
            TempData["SuccessMessage"] = "Question deleted.";
        }
        else
        {
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message ?? "Unable to delete question.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateFormDropdownsAsync(int? selectedTopicId, CancellationToken cancellationToken)
    {
        var topics = await dbContext.Topics
            .AsNoTracking()
            .Include(t => t.Module)
            .OrderBy(t => t.Module!.Name)
            .ThenBy(t => t.DisplayOrder)
            .Select(t => new
            {
                t.TopicId,
                Label = (t.Module != null ? t.Module.Name + " - " : "") + t.Name
            })
            .ToListAsync(cancellationToken);

        ViewBag.Topics = new SelectList(topics, "TopicId", "Label", selectedTopicId);
    }

    private async Task PopulateFilterDropdownsAsync(int? selectedModuleId, int? selectedTopicId, CancellationToken cancellationToken)
    {
        var modules = await dbContext.Modules
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync(cancellationToken);

        var topics = await dbContext.Topics
            .AsNoTracking()
            .OrderBy(t => t.DisplayOrder)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        ViewBag.Modules = new SelectList(modules, "ModuleId", "Name", selectedModuleId);
        ViewBag.Topics = new SelectList(topics, "TopicId", "Name", selectedTopicId);
    }
}