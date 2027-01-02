using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Questions;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Controllers;

/// <summary>Question bank to and from Excel (A07), shared by /Admin/QuestionImport and /Instructor/QuestionImport.</summary>
public abstract class QuestionImportControllerBase(IQuestionExchangeService exchange) : Controller
{
    private const string Page = "~/Views/Shared/QuestionImport/Index.cshtml";
    private const long MaxBytes = 5 * 1024 * 1024;

    protected abstract bool IsAdmin { get; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public IActionResult Index() => Show(null);

    private IActionResult Show(QuestionImportResult? result)
    {
        ViewData["BankUrl"] = IsAdmin ? "/Admin/QuestionBank" : "/Instructor/Questions";
        return View(Page, result);
    }

    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Index(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) ModelState.AddModelError("file", "Vui lòng chọn file Excel.");
        else if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) ModelState.AddModelError("file", "Chỉ nhận file .xlsx.");
        else if (file.Length > MaxBytes) ModelState.AddModelError("file", "File lớn hơn 5 MB.");
        if (!ModelState.IsValid) return Show(null);

        await using var stream = file!.OpenReadStream();
        return Show(await exchange.ImportAsync(stream, UserId, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Template(CancellationToken ct) =>
        File(await exchange.TemplateAsync(ct), ExcelTables.ContentType, "mau-nhap-cau-hoi.xlsx");

    [HttpGet]
    public async Task<IActionResult> Export([FromQuery] QuestionFilterVm filter, CancellationToken ct) =>
        File(await exchange.ExportAsync(filter, IsAdmin ? null : UserId, ct), ExcelTables.ContentType, $"ngan-hang-cau-hoi-{DateTime.Now:yyyyMMdd}.xlsx");
}
