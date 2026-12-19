using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.Lessons;

public class LessonFilter
{
    public string? Search { get; set; }
    public int? TopicId { get; set; }
    public bool Mine { get; set; }
    public int Page { get; set; } = 1;
}

public record LessonListItem(int Id, string Title, string ModuleName, string TopicName, int Slides, bool IsPublished,
    string CreatorName, bool CanEdit, DateTime UpdatedAt);

public class LessonIndexViewModel
{
    public PaginatedList<LessonListItem> Lessons { get; init; } = null!;
    public LessonFilter Filter { get; init; } = new();
    public SelectList Topics { get; init; } = null!;
}

public class SlideInput
{
    [Required(ErrorMessage = "Mỗi slide cần có tiêu đề.")]
    [StringLength(200, ErrorMessage = "Tiêu đề slide tối đa 200 ký tự.")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Quill Delta JSON from the editor.</summary>
    public string? Content { get; set; }
}

public class LessonFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hãy chọn chủ đề.")]
    [Display(Name = "Chủ đề")]
    public int TopicId { get; set; }

    [Required(ErrorMessage = "Hãy nhập tên bài học.")]
    [StringLength(200, ErrorMessage = "Tên bài học tối đa 200 ký tự.")]
    [Display(Name = "Tên bài học")]
    public string Title { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Tóm tắt tối đa 500 ký tự.")]
    [Display(Name = "Tóm tắt")]
    public string? Summary { get; set; }

    [Range(0, 999, ErrorMessage = "Thứ tự từ 0 đến 999.")]
    [Display(Name = "Thứ tự trong chủ đề")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Công bố cho học viên")]
    public bool IsPublished { get; set; }

    public List<SlideInput> Slides { get; set; } = [];

    public SelectList? Topics { get; set; }
}

public record LessonSlideView(int Number, string Title, string? Content);

/// <summary>One slide of a lesson as shown to a learner (or previewed by its author).</summary>
public class LessonReaderViewModel
{
    public int LessonId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ModuleName { get; init; } = string.Empty;
    public string TopicName { get; init; } = string.Empty;
    public int TopicId { get; init; }
    public int SlideCount { get; init; }
    public LessonSlideView Slide { get; init; } = null!;
    public IReadOnlyList<string> SlideTitles { get; init; } = [];
    public bool IsCompleted { get; init; }
    public bool IsPreview { get; init; }
    public int? NextLessonId { get; init; }
    public string? NextLessonTitle { get; init; }
}

public record CatalogLesson(int Id, string Title, string? Summary, int Slides, int LastSlide, bool Completed);

public record CatalogTopic(int TopicId, string Name, IReadOnlyList<CatalogLesson> Lessons);

public record CatalogModule(int ModuleId, string Name, IReadOnlyList<CatalogTopic> Topics);

public class LessonCatalogViewModel
{
    public IReadOnlyList<CatalogModule> Modules { get; init; } = [];
    public int Total => Modules.Sum(m => m.Topics.Sum(t => t.Lessons.Count));
    public int Completed => Modules.Sum(m => m.Topics.Sum(t => t.Lessons.Count(l => l.Completed)));
}
