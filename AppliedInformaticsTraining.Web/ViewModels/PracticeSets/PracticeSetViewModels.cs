using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.PracticeSets;

// ---------------- Staff: practical bank and practice sets ----------------

public class PracticeSetFilter
{
    public string? Search { get; set; }
    /// <summary>"mine" (default for instructors) or "all": the bank and the sets are shared between instructors.</summary>
    public string? Scope { get; set; }
    public int Page { get; set; } = 1;
}

public record PracticeSetListItem(int Id, string Title, int ExerciseCount, int AssignmentCount, string CreatedBy,
    DateTime CreatedAt, bool CanEdit);

public record BankExerciseItem(int Id, string Title, OfficeApp App, int TopicId, string TopicName, decimal MaxScore,
    int CriteriaCount, bool HasSolution, string? Description = null);

public class BankFilter
{
    public string? Search { get; set; }
    public OfficeApp? App { get; set; }
    public int? TopicId { get; set; }
    public int Page { get; set; } = 1;
}

public class BankIndexViewModel
{
    public BankFilter Filter { get; init; } = new();
    public PaginatedList<BankExerciseItem> Items { get; init; } = null!;
    public IReadOnlyDictionary<OfficeApp, int> Counts { get; init; } = new Dictionary<OfficeApp, int>();
    public IReadOnlyList<SelectListItem> Topics { get; init; } = [];
}

public class PracticeSetFormViewModel
{
    public int? Id { get; set; }

    [Display(Name = "Tên đề luyện tập")]
    [Required(ErrorMessage = "Vui lòng nhập tên đề luyện tập."), StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Mô tả / hướng dẫn chung")]
    [StringLength(2000)]
    public string? Description { get; set; }

    public List<int> ExerciseIds { get; set; } = [];

    public IReadOnlyList<BankExerciseItem> Bank { get; set; } = [];
}

public class PracticeAssignInput : IValidatableObject
{
    [Display(Name = "Lớp")]
    [Range(1, int.MaxValue, ErrorMessage = "Hãy chọn lớp.")]
    public int ClassId { get; set; }

    [Display(Name = "Mở đề từ")]
    public DateTime OpenAt { get; set; } = DateTime.Now.Date;

    [Display(Name = "Hạn nộp")]
    public DateTime? DueAt { get; set; }

    [Display(Name = "Mở đáp án tham khảo")]
    public SolutionOpenMode SolutionMode { get; set; } = SolutionOpenMode.AfterGraded;

    [Display(Name = "Ngày mở đáp án")]
    public DateTime? SolutionOpenAt { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueAt is { } due && due <= OpenAt)
            yield return new ValidationResult("Hạn nộp phải sau thời điểm mở đề.", [nameof(DueAt)]);
        if (SolutionMode == SolutionOpenMode.FromDate && SolutionOpenAt is null)
            yield return new ValidationResult("Hãy chọn ngày mở đáp án.", [nameof(SolutionOpenAt)]);
        if (SolutionMode == SolutionOpenMode.AfterDue && DueAt is null)
            yield return new ValidationResult("Chế độ \"Sau hạn nộp\" cần có hạn nộp.", [nameof(DueAt)]);
    }
}

public record PracticeAssignmentRow(int Id, int ClassId, string ClassCode, string ClassName, DateTime OpenAt, DateTime? DueAt,
    SolutionOpenMode SolutionMode, DateTime? SolutionOpenAt, int Learners, int Submitted, int Graded, bool ClassLocked,
    bool CanManage);

public class PracticeSetDetailsViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public bool CanEdit { get; init; }
    public bool IsAdmin { get; init; }
    public IReadOnlyList<BankExerciseItem> Items { get; init; } = [];
    public IReadOnlyList<PracticeAssignmentRow> Assignments { get; init; } = [];
    public IReadOnlyList<SelectListItem> ClassOptions { get; init; } = [];
    public PracticeAssignInput Assign { get; set; } = new();
}

public record ProgressCell(int ExerciseId, int? SubmissionId, SubmissionStatus? Status, decimal? Score, decimal MaxScore,
    DateTime? SubmittedAt, bool Late);

public record LearnerProgressRow(string LearnerName, string UserName, IReadOnlyList<ProgressCell> Cells);

public class AssignmentProgressViewModel
{
    public int AssignmentId { get; init; }
    public int PracticeSetId { get; init; }
    public string SetTitle { get; init; } = string.Empty;
    public string ClassCode { get; init; } = string.Empty;
    public DateTime OpenAt { get; init; }
    public DateTime? DueAt { get; init; }
    public IReadOnlyList<(int Id, string Title, decimal MaxScore)> Exercises { get; init; } = [];
    public IReadOnlyList<LearnerProgressRow> Rows { get; init; } = [];
}

// ---------------- Learner ----------------

public record LearnerExerciseItem(int ExerciseId, string Title, OfficeApp App, string TopicName, decimal MaxScore,
    SubmissionStatus? Status, decimal? Score);

public class LearnerAssignmentViewModel
{
    public int AssignmentId { get; init; }
    public string SetTitle { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public DateTime OpenAt { get; init; }
    public DateTime? DueAt { get; init; }
    public bool IsOpen { get; init; }
    public bool IsPastDue { get; init; }
    public bool IsReadOnly { get; init; }
    public string? ReadOnlyReason { get; init; }
    public SolutionOpenMode SolutionMode { get; init; }
    public DateTime? SolutionOpenAt { get; init; }
    public IReadOnlyList<LearnerExerciseItem> Exercises { get; init; } = [];
}

/// <summary>What a learner may do with one exercise, from the assignments of their classes (checked on every request).</summary>
public record ExerciseAccess(bool CanView, bool CanSubmit, string? SubmitBlockedReason, bool CanSeeSolution,
    string? SolutionHint, DateTime? DueAt)
{
    public static readonly ExerciseAccess None = new(false, false, "Bài này không thuộc đề luyện tập nào của lớp bạn.", false, null, null);
}
