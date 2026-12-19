using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Office application a practical exercise is done in (B3: the practical bank is split by application).</summary>
public enum OfficeApp
{
    [Display(Name = "Word")] Word = 1,
    [Display(Name = "Excel")] Excel = 2,
    [Display(Name = "PowerPoint")] PowerPoint = 3
}

/// <summary>When learners of a class may see the reference solution of a practice set (B6).</summary>
public enum SolutionOpenMode
{
    [Display(Name = "Ngay khi mở đề")] Immediately = 0,
    [Display(Name = "Sau hạn nộp")] AfterDue = 1,
    [Display(Name = "Sau khi bài được chấm")] AfterGraded = 2,
    [Display(Name = "Từ ngày cụ thể")] FromDate = 3,
    [Display(Name = "Không mở")] Never = 4
}

/// <summary>"Đề luyện tập": a set of practical exercises picked from the shared practical bank (B4).</summary>
public class PracticeSet
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required, StringLength(450)]
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<PracticeSetItem> Items { get; set; } = new List<PracticeSetItem>();

    public ICollection<PracticeAssignment> Assignments { get; set; } = new List<PracticeAssignment>();
}

public class PracticeSetItem
{
    public int PracticeSetId { get; set; }
    public PracticeSet? PracticeSet { get; set; }

    public int PracticalExerciseId { get; set; }
    public PracticalExercise? PracticalExercise { get; set; }

    public int DisplayOrder { get; set; }
}

/// <summary>A practice set given to one class, with its open / due dates and the solution opening rule.</summary>
public class PracticeAssignment
{
    public int Id { get; set; }

    public int PracticeSetId { get; set; }
    public PracticeSet? PracticeSet { get; set; }

    public int ClassId { get; set; }
    public CourseClass? Class { get; set; }

    public DateTime OpenAt { get; set; }

    /// <summary>Null = no deadline. Submissions are refused after it.</summary>
    public DateTime? DueAt { get; set; }

    public SolutionOpenMode SolutionMode { get; set; } = SolutionOpenMode.AfterGraded;

    /// <summary>Only for <see cref="SolutionOpenMode.FromDate"/>.</summary>
    public DateTime? SolutionOpenAt { get; set; }

    [Required, StringLength(450)]
    public string AssignedById { get; set; } = string.Empty;

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
