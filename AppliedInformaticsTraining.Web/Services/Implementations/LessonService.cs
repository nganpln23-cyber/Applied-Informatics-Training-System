using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Lessons;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public static class LessonAuditActions
{
    public const string Created = "Lesson created";
    public const string Updated = "Lesson updated";
    public const string Deleted = "Lesson deleted";
}

public class LessonService(ApplicationDbContext db, IClassAccessService classAccess, IAuditService audit) : ILessonService
{
    public const int MaxSlides = 40;

    // ------------------------------------------------------------------ authoring

    public async Task<LessonIndexViewModel> SearchAsync(LessonFilter filter, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var q = db.Lessons.AsNoTracking().AsQueryable();
        // Instructors see published lessons of everyone plus their own drafts.
        if (!isAdmin) q = q.Where(l => l.IsPublished || l.CreatedById == userId);
        if (filter.Mine) q = q.Where(l => l.CreatedById == userId);
        if (filter.TopicId is { } t) q = q.Where(l => l.TopicId == t);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            q = q.Where(l => l.Title.Contains(s) || l.Topic!.Name.Contains(s));
        }

        var projected = q.OrderBy(l => l.Topic!.Module!.Name).ThenBy(l => l.Topic!.DisplayOrder).ThenBy(l => l.DisplayOrder).ThenBy(l => l.Id)
            .Select(l => new LessonListItem(l.Id, l.Title, l.Topic!.Module!.Name, l.Topic.Name, l.Slides.Count, l.IsPublished,
                l.CreatedBy!.FullName, isAdmin || l.CreatedById == userId, l.UpdatedAt ?? l.CreatedAt));

        return new LessonIndexViewModel
        {
            Lessons = await PaginatedList<LessonListItem>.CreateAsync(projected, filter.Page, 20),
            Filter = filter,
            Topics = await TopicListAsync(filter.TopicId, ct)
        };
    }

    private async Task<SelectList> TopicListAsync(int? selected, CancellationToken ct)
    {
        var topics = await db.Topics.AsNoTracking().Where(t => t.IsActive && t.Module!.IsActive)
            .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Select(t => new { t.TopicId, Name = t.Module!.Name + " / " + t.Name })
            .ToListAsync(ct);
        return new SelectList(topics, "TopicId", "Name", selected);
    }

    public async Task<LessonFormViewModel> NewFormAsync(int? topicId, CancellationToken ct = default)
    {
        var form = new LessonFormViewModel
        {
            TopicId = topicId ?? 0,
            Slides = [new SlideInput { Title = "Giới thiệu" }]
        };
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task<LessonFormViewModel?> GetFormAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var lesson = await db.Lessons.AsNoTracking().Include(l => l.Slides)
            .FirstOrDefaultAsync(l => l.Id == id && (isAdmin || l.CreatedById == userId), ct);
        if (lesson is null) return null;
        var form = new LessonFormViewModel
        {
            Id = lesson.Id, TopicId = lesson.TopicId, Title = lesson.Title, Summary = lesson.Summary,
            DisplayOrder = lesson.DisplayOrder, IsPublished = lesson.IsPublished,
            Slides = lesson.Slides.OrderBy(s => s.DisplayOrder).Select(s => new SlideInput { Title = s.Title, Content = s.Content }).ToList()
        };
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task FillLookupsAsync(LessonFormViewModel form, CancellationToken ct = default) =>
        form.Topics = await TopicListAsync(form.TopicId, ct);

    public async Task<(OperationResult Result, int Id)> SaveAsync(LessonFormViewModel form, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        if (form.Slides.Count == 0) return (OperationResult.Fail("Bài học cần ít nhất một slide."), 0);
        if (form.Slides.Count > MaxSlides) return (OperationResult.Fail($"Một bài học tối đa {MaxSlides} slide."), 0);
        if (!await db.Topics.AnyAsync(t => t.TopicId == form.TopicId && t.IsActive && t.Module!.IsActive, ct))
            return (OperationResult.Fail(nameof(form.TopicId), "Hãy chọn một chủ đề đang hoạt động."), 0);

        var slides = new List<LessonSlide>();
        for (var i = 0; i < form.Slides.Count; i++)
        {
            var input = form.Slides[i];
            var content = OnlineAnswerHelper.Validate(input.Content, allowLessonImages: true);
            if (!content.Ok) return (OperationResult.Fail($"Slide {i + 1}: {content.Error}"), 0);
            slides.Add(new LessonSlide { DisplayOrder = i + 1, Title = input.Title.Trim(), Content = content.Json });
        }

        Lesson? lesson;
        if (form.Id == 0)
        {
            lesson = new Lesson { CreatedById = userId };
            db.Lessons.Add(lesson);
        }
        else
        {
            lesson = await db.Lessons.Include(l => l.Slides)
                .FirstOrDefaultAsync(l => l.Id == form.Id && (isAdmin || l.CreatedById == userId), ct);
            if (lesson is null) return (OperationResult.Fail("Không tìm thấy bài học hoặc bạn không có quyền sửa."), 0);
            db.LessonSlides.RemoveRange(lesson.Slides);
            lesson.UpdatedAt = DateTime.UtcNow;
        }

        lesson.TopicId = form.TopicId;
        lesson.Title = form.Title.Trim();
        lesson.Summary = string.IsNullOrWhiteSpace(form.Summary) ? null : form.Summary.Trim();
        lesson.DisplayOrder = form.DisplayOrder;
        lesson.IsPublished = form.IsPublished;
        foreach (var s in slides) lesson.Slides.Add(s);

        await db.SaveChangesAsync(ct);
        await audit.LogAsync(form.Id == 0 ? LessonAuditActions.Created : LessonAuditActions.Updated, $"Lesson #{lesson.Id}",
            $"{lesson.Title} ({slides.Count} slide{(lesson.IsPublished ? ", công bố" : ", nháp")})");
        return (OperationResult.Ok(), lesson.Id);
    }

    public async Task<OperationResult> DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var lesson = await db.Lessons.FirstOrDefaultAsync(l => l.Id == id && (isAdmin || l.CreatedById == userId), ct);
        if (lesson is null) return OperationResult.Fail("Không tìm thấy bài học hoặc bạn không có quyền xoá.");
        db.Lessons.Remove(lesson); // slides and learner progress are removed with it (cascade)
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(LessonAuditActions.Deleted, $"Lesson #{id}", lesson.Title);
        return OperationResult.Ok();
    }

    public async Task<LessonReaderViewModel?> GetPreviewAsync(int id, int slide, string userId, bool isAdmin, CancellationToken ct = default)
    {
        // Authors and admins preview drafts; other instructors may read published lessons (shared content).
        var ok = await db.Lessons.AnyAsync(l => l.Id == id && (isAdmin || l.CreatedById == userId || l.IsPublished), ct);
        return ok ? await BuildReaderAsync(id, slide, null, preview: true, ct) : null;
    }

    // ------------------------------------------------------------------ learners

    /// <summary>Published lessons of the modules of the learner's classes (read access also in locked classes).</summary>
    private IQueryable<Lesson> Readable(string learnerId)
    {
        var classIds = classAccess.EnrolledClassIds(learnerId);
        var modules = db.Classes.Where(c => classIds.Contains(c.ClassId)).Select(c => c.ModuleId);
        return db.Lessons.AsNoTracking().Where(l => l.IsPublished && l.Topic!.IsActive && l.Topic.Module!.IsActive
                                                     && modules.Contains(l.Topic.ModuleId));
    }

    public async Task<LessonCatalogViewModel> GetCatalogAsync(string learnerId, CancellationToken ct = default)
    {
        var lessons = await Readable(learnerId)
            .Select(l => new
            {
                l.Id, l.Title, l.Summary, l.DisplayOrder, Slides = l.Slides.Count,
                l.TopicId, TopicName = l.Topic!.Name, TopicOrder = l.Topic.DisplayOrder, l.Topic.ModuleId, ModuleName = l.Topic.Module!.Name
            })
            .ToListAsync(ct);
        var ids = lessons.Select(l => l.Id).ToList();
        var progress = await db.LessonProgress.AsNoTracking().Where(p => p.LearnerId == learnerId && ids.Contains(p.LessonId))
            .ToDictionaryAsync(p => p.LessonId, ct);

        return new LessonCatalogViewModel
        {
            Modules = lessons.GroupBy(l => new { l.ModuleId, l.ModuleName }).OrderBy(g => g.Key.ModuleName)
                .Select(m => new CatalogModule(m.Key.ModuleId, m.Key.ModuleName,
                    m.GroupBy(l => new { l.TopicId, l.TopicName, l.TopicOrder }).OrderBy(g => g.Key.TopicOrder).ThenBy(g => g.Key.TopicName)
                        .Select(t => new CatalogTopic(t.Key.TopicId, t.Key.TopicName,
                            t.OrderBy(l => l.DisplayOrder).ThenBy(l => l.Id).Select(l =>
                            {
                                var p = progress.GetValueOrDefault(l.Id);
                                return new CatalogLesson(l.Id, l.Title, l.Summary, l.Slides, Math.Min(p?.LastSlide ?? 0, l.Slides),
                                    p?.CompletedAt != null);
                            }).ToList())).ToList()))
                .ToList()
        };
    }

    public async Task<LessonReaderViewModel?> ReadAsync(int id, int slide, string learnerId, CancellationToken ct = default)
    {
        if (!await Readable(learnerId).AnyAsync(l => l.Id == id, ct)) return null;
        var model = await BuildReaderAsync(id, slide, learnerId, preview: false, ct);
        if (model is null) return null;

        var p = await db.LessonProgress.FirstOrDefaultAsync(x => x.LessonId == id && x.LearnerId == learnerId, ct);
        if (p is null)
        {
            db.LessonProgress.Add(new LessonProgress { LessonId = id, LearnerId = learnerId, LastSlide = model.Slide.Number });
        }
        else if (model.Slide.Number > p.LastSlide)
        {
            p.LastSlide = model.Slide.Number;
            p.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        return model;
    }

    public async Task<bool> CompleteAsync(int id, string learnerId, CancellationToken ct = default)
    {
        if (!await Readable(learnerId).AnyAsync(l => l.Id == id, ct)) return false;
        var count = await db.LessonSlides.CountAsync(s => s.LessonId == id, ct);
        var p = await db.LessonProgress.FirstOrDefaultAsync(x => x.LessonId == id && x.LearnerId == learnerId, ct);
        if (p is null)
        {
            p = new LessonProgress { LessonId = id, LearnerId = learnerId };
            db.LessonProgress.Add(p);
        }
        p.LastSlide = Math.Max(p.LastSlide, count);
        p.CompletedAt ??= DateTime.UtcNow;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task<LessonReaderViewModel?> BuildReaderAsync(int id, int slide, string? learnerId, bool preview, CancellationToken ct)
    {
        var lesson = await db.Lessons.AsNoTracking()
            .Where(l => l.Id == id)
            .Select(l => new
            {
                l.Id, l.Title, l.TopicId, l.DisplayOrder, TopicName = l.Topic!.Name, ModuleName = l.Topic.Module!.Name,
                Titles = l.Slides.OrderBy(s => s.DisplayOrder).Select(s => s.Title).ToList()
            })
            .FirstOrDefaultAsync(ct);
        if (lesson is null || lesson.Titles.Count == 0) return null;

        var number = Math.Clamp(slide, 1, lesson.Titles.Count);
        var current = await db.LessonSlides.AsNoTracking().Where(s => s.LessonId == id)
            .OrderBy(s => s.DisplayOrder).Skip(number - 1).Select(s => new { s.Title, s.Content }).FirstAsync(ct);

        int? nextId = null;
        string? nextTitle = null;
        var completed = false;
        if (learnerId != null)
        {
            var next = await Readable(learnerId)
                .Where(l => l.TopicId == lesson.TopicId && (l.DisplayOrder > lesson.DisplayOrder || (l.DisplayOrder == lesson.DisplayOrder && l.Id > lesson.Id)))
                .OrderBy(l => l.DisplayOrder).ThenBy(l => l.Id).Select(l => new { l.Id, l.Title }).FirstOrDefaultAsync(ct);
            nextId = next?.Id;
            nextTitle = next?.Title;
            completed = await db.LessonProgress.AnyAsync(p => p.LessonId == id && p.LearnerId == learnerId && p.CompletedAt != null, ct);
        }

        return new LessonReaderViewModel
        {
            LessonId = lesson.Id, Title = lesson.Title, ModuleName = lesson.ModuleName, TopicName = lesson.TopicName, TopicId = lesson.TopicId,
            SlideCount = lesson.Titles.Count, SlideTitles = lesson.Titles,
            Slide = new LessonSlideView(number, current.Title, current.Content),
            IsCompleted = completed, IsPreview = preview, NextLessonId = nextId, NextLessonTitle = nextTitle
        };
    }
}
