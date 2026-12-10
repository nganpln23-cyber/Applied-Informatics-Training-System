using System.Security.Claims;
using AppliedInformaticsTraining.Web.Data;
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