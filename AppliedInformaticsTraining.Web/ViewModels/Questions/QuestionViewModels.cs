using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Http;

namespace AppliedInformaticsTraining.Web.ViewModels.Questions;

public class AnswerOptionInputVm
{
    public int? OptionId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập nội dung đáp án.")]
    [StringLength(1000, ErrorMessage = "Nội dung đáp án tối đa 1000 ký tự.")]
    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public int DisplayOrder { get; set; } = 1;
}

public class QuestionFormVm
{
    public int? QuestionId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn chủ đề.")]
    [Display(Name = "Chủ đề")]
    public int TopicId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập nội dung câu hỏi.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Nội dung câu hỏi phải từ 5 đến 2000 ký tự.")]
    [Display(Name = "Nội dung câu hỏi")]
    public string Content { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Độ khó")]
    public QuestionDifficulty Difficulty { get; set; } = QuestionDifficulty.Easy;

    [Required]
    [Display(Name = "Loại câu hỏi")]
    public QuestionType QuestionType { get; set; } = QuestionType.SingleChoice;

    [StringLength(2000)]
    [Display(Name = "Giải thích")]
    public string? Explanation { get; set; }

    [Display(Name = "Xuất bản câu hỏi")]
    public bool IsPublished { get; set; }

    /// <summary>Existing relative path under wwwroot when editing.</summary>
    public string? ExistingImagePath { get; set; }

    [Display(Name = "Hình minh hoạ")]
    public IFormFile? ImageFile { get; set; }
    [Display(Name = "Xoá hình hiện tại")]
    public bool RemoveImage { get; set; }

    public List<AnswerOptionInputVm> Options { get; set; } =
    [
        new() { DisplayOrder = 1 },
        new() { DisplayOrder = 2 },
        new() { DisplayOrder = 3 },
        new() { DisplayOrder = 4 }
    ];
}

public class QuestionFilterVm
{
    public string? SearchText { get; set; }
    public int? ModuleId { get; set; }
    public int? TopicId { get; set; }
    public QuestionDifficulty? Difficulty { get; set; }
    public QuestionType? QuestionType { get; set; }
    public bool? IsPublished { get; set; }
    public string? CreatedById { get; set; }
    public string SortBy { get; set; } = "newest";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class QuestionListItemVm
{
    public int QuestionId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int TopicId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public QuestionDifficulty Difficulty { get; set; }
    public QuestionType QuestionType { get; set; }
    public bool IsPublished { get; set; }
    public int OptionCount { get; set; }
    public int CorrectOptionCount { get; set; }
    public bool HasImage { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class PagedResultVm<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
}