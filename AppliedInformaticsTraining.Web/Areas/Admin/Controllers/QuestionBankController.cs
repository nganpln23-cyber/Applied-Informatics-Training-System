using System.Security.Claims;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Questions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class QuestionBankController(
    ApplicationDbContext dbContext,
    IQuestionBankService questionBankService,
    IQuestionImageService imageService) : Controller
{
    public async Task<IActionResult> Index(QuestionFilterVm filter, CancellationToken cancellationToken)
    {
        var paged = await questionBankService.GetPagedQuestionsAsync(
            filter,
            currentUserId: null,
            onlyOwnedByUser: false,
            cancellationToken);

        var modules = await dbContext.Modules.AsNoTracking().OrderBy(m => m.Name).ToListAsync(cancellationToken);
        var topics = await dbContext.Topics.AsNoTracking().OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name).ToListAsync(cancellationToken);

        ViewBag.Modules = new SelectList(modules, "ModuleId", "Name", filter.ModuleId);
        ViewBag.Topics = new SelectList(topics, "TopicId", "Name", filter.TopicId);
        ViewData["Filter"] = filter;
        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateFormTopicsAsync(null, cancellationToken);
        return View(new QuestionFormVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionFormVm model, CancellationToken cancellationToken)
    {
        string? uploadedPath = null;
        model.ExistingImagePath = null; // only a file uploaded with this form, never a path sent by the browser
        if (model.ImageFile is not null)
        {
            var upload = await imageService.SaveQuestionImageAsync(model.ImageFile, cancellationToken);
            if (upload.Succeeded) model.ExistingImagePath = uploadedPath = upload.RelativePath;
            else ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Ảnh không hợp lệ.");
        }

        if (ModelState.IsValid)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var result = await questionBankService.CreateAsync(model, userId, cancellationToken);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Đã tạo câu hỏi.";
                return RedirectToAction(nameof(Index));
            }
            result.AddTo(ModelState, nameof(model.TopicId), nameof(model.Content), nameof(model.IsPublished));
        }

        imageService.DeleteQuestionImage(uploadedPath);
        model.ExistingImagePath = null;
        await PopulateFormTopicsAsync(model.TopicId, cancellationToken);
        return View(model);
    }

    // Admin may edit any question, whoever created it (the form is the instructor's, shared).
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var vm = await questionBankService.GetForEditAsync(id, userId, isAdmin: true, cancellationToken);
        if (vm is null)
        {
            return NotFound();
        }

        await PopulateFormTopicsAsync(vm.TopicId, cancellationToken);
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
        var currentVm = await questionBankService.GetForEditAsync(id, userId, isAdmin: true, cancellationToken);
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
                ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Ảnh không hợp lệ.");
            }
            else
            {
                newUploadedPath = upload.RelativePath;
                model.ExistingImagePath = newUploadedPath;
                model.RemoveImage = false;
            }
        }
        else
        {
            model.ExistingImagePath = model.RemoveImage ? null : currentVm.ExistingImagePath;
        }

        if (ModelState.IsValid)
        {
            var result = await questionBankService.UpdateAsync(model, userId, isAdmin: true, cancellationToken);
            if (result.Succeeded)
            {
                if (currentVm.ExistingImagePath != model.ExistingImagePath)
                {
                    imageService.DeleteQuestionImage(currentVm.ExistingImagePath);
                }
                TempData["SuccessMessage"] = "Đã cập nhật câu hỏi.";
                return RedirectToAction(nameof(Index));
            }
            result.AddTo(ModelState, nameof(model.TopicId), nameof(model.Content), nameof(model.IsPublished));
        }

        imageService.DeleteQuestionImage(newUploadedPath);
        await PopulateFormTopicsAsync(model.TopicId, cancellationToken);
        return View(model);
    }

    private async Task PopulateFormTopicsAsync(int? selectedTopicId, CancellationToken cancellationToken)
    {
        var topics = await dbContext.Topics.AsNoTracking()
            .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder)
            .Select(t => new { t.TopicId, Label = (t.Module != null ? t.Module.Name + " - " : "") + t.Name })
            .ToListAsync(cancellationToken);
        ViewBag.Topics = new SelectList(topics, "TopicId", "Label", selectedTopicId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublish(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await questionBankService.TogglePublishAsync(id, userId, isAdmin: true, cancellationToken);
        var errorMessage = result.Errors.FirstOrDefault()?.Message ?? "Không thể cập nhật trạng thái.";

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Đã cập nhật trạng thái xuất bản." : errorMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var existing = await questionBankService.GetForEditAsync(id, userId, isAdmin: true, cancellationToken);
        var result = await questionBankService.DeleteAsync(id, userId, isAdmin: true, cancellationToken);

        if (result.Succeeded)
        {
            imageService.DeleteQuestionImage(existing?.ExistingImagePath);
            TempData["SuccessMessage"] = "Đã xoá câu hỏi.";
        }
        else
        {
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault()?.Message ?? "Không thể xoá câu hỏi.";
        }

        return RedirectToAction(nameof(Index));
    }
}