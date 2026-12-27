using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.ViewModels;

namespace AppliedInformaticsTraining.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        // Only content a learner can actually use is counted (active modules/topics, published questions/exams).
        var model = new HomeStatsViewModel
        {
            Modules = await _db.Modules.CountAsync(m => m.IsActive, ct),
            Topics = await _db.Topics.CountAsync(t => t.IsActive && t.Module!.IsActive, ct),
            Questions = await _db.Questions.CountAsync(q => q.IsPublished, ct),
            Exams = await _db.Exams.CountAsync(e => e.IsPublished, ct),
            PracticalTasks = await _db.PracticalExercises.CountAsync(p => p.Topic!.IsActive, ct),
        };
        return View(model);
    }

    /// <summary>Page for empty 4xx answers (UseStatusCodePagesWithReExecute in Program.cs); keeps the original status code.</summary>
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusPage(int code = 404) => View(code);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(string? id = null)
    {
        return View(new ErrorViewModel { RequestId = id ?? Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
