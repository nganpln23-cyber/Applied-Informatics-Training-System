using System.Security.Claims;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.ViewComponents;

public record MenuLeaf(string Href, string Label, bool IsActive, bool IsDone);

public record MenuAppGroup(string Name, string Tone, IReadOnlyList<MenuLeaf> Items)
{
    public bool IsOpen => Items.Any(i => i.IsActive);
}

/// <summary>Collapsible menu entry: overview link, then Word / Excel / PowerPoint with their items.</summary>
public record MenuTree(string Label, string Icon, string Href, string AllLabel, bool IsOpen, bool IsAllActive, IReadOnlyList<MenuAppGroup> Groups);

/// <summary>
/// Learner sidebar: lessons, practical exercises and review games are grouped by Office application;
/// practice and exams mix the applications, so they stay plain links.
/// </summary>
public class LearnerMenuViewComponent(ILessonService lessons, IPracticalAccessService practical, IStudyGameService games) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var learnerId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var ct = HttpContext.RequestAborted;

        var lessonItems = (await lessons.GetCatalogAsync(learnerId, ct)).Modules
            .SelectMany(m => m.Topics.SelectMany(t => t.Lessons.Select(l =>
                (App: StudyArt.App(m.Name, t.Name), Leaf: Leaf($"/Lessons/Read/{l.Id}", l.Title, l.Completed)))));
        var exerciseItems = (await practical.GetLearnerAssignmentsAsync(learnerId, ct))
            .Where(a => a.IsOpen).SelectMany(a => a.Exercises).DistinctBy(e => e.ExerciseId)
            .Select(e => (App: (OfficeApp?)e.App, Leaf: Leaf($"/PracticalTask/Details/{e.ExerciseId}", e.Title, e.Status is not null)));
        var gameItems = (await games.GetCatalogAsync(learnerId, ct)).Modules
            .SelectMany(m => m.Topics.SelectMany(t => t.Games.Select(g =>
                (App: StudyArt.App(m.Name, t.Name), Leaf: Leaf($"/StudyGames/Play/{g.Id}", g.Title, g.Plays > 0)))));

        return View(new[]
        {
            Tree("Bài học", "book", "/Lessons", "Lộ trình bài học", lessonItems),
            Tree("Bài thực hành", "file", "/PracticalTask", "Tất cả bài thực hành", exerciseItems),
            Tree("Bài ôn", "puzzle", "/StudyGames", "Tất cả trò chơi ôn tập", gameItems),
        });
    }

    private string CurrentPath => (Request.Path.Value ?? "/").TrimEnd('/');

    private MenuLeaf Leaf(string href, string label, bool done) =>
        new(href, label, CurrentPath.Equals(href, StringComparison.OrdinalIgnoreCase), done);

    private MenuTree Tree(string label, string icon, string href, string allLabel, IEnumerable<(OfficeApp? App, MenuLeaf Leaf)> items)
    {
        var byApp = items.ToLookup(i => i.App, i => i.Leaf);
        var groups = Enum.GetValues<OfficeApp>()
            .Select(app => new MenuAppGroup(app.ToDisplay(), StudyArt.Tone(app), byApp[app].ToList()))
            .ToList();
        if (byApp[null].Any()) groups.Add(new MenuAppGroup("Khác", StudyArt.Tone(null), byApp[null].ToList()));

        var path = CurrentPath;
        var isAll = path.Equals(href, StringComparison.OrdinalIgnoreCase);
        return new MenuTree(label, icon, href, allLabel, isAll || path.StartsWith(href + "/", StringComparison.OrdinalIgnoreCase), isAll, groups);
    }
}
