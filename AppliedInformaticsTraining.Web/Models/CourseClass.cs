using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// A class (lớp học) of one subject (Module), taught by exactly one instructor, with its own timetable and enrolled
/// learners. After <see cref="EndDate"/> the class locks itself; an Admin can also lock / unlock it by hand.
/// </summary>
public class CourseClass
{
    public int ClassId { get; set; }

    [Required, StringLength(20, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Subject (môn học). One subject has many classes.</summary>
    public int ModuleId { get; set; }
    public Module? Module { get; set; }

    /// <summary>The one instructor in charge of the class.</summary>
    [Required]
    public string InstructorId { get; set; } = string.Empty;
    public ApplicationUser? Instructor { get; set; }

    /// <summary>First day of the course (date only).</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Last day of the course (date only). The day after, the class is locked automatically.</summary>
    public DateTime EndDate { get; set; }

    /// <summary>Number of timetable sessions (default 15).</summary>
    [Range(1, 60)]
    public int SessionCount { get; set; } = 15;

    /// <summary>Weekdays the class meets, as DayOfWeek numbers ("1,4" = Monday and Thursday). Used to build the timetable.</summary>
    [Required, StringLength(20)]
    public string StudyDays { get; set; } = "1,4";

    /// <summary>Auto = locked only after EndDate; Locked / Unlocked = set by an Admin and wins over the date.</summary>
    public ClassLockMode LockMode { get; set; } = ClassLockMode.Auto;

    [StringLength(500)]
    public string? LockReason { get; set; }

    public DateTime? LockChangedAt { get; set; }

    public string? LockChangedById { get; set; }

    [Required]
    public string CreatedById { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<ClassEnrollment> Enrollments { get; set; } = new List<ClassEnrollment>();

    public ICollection<ClassSession> Sessions { get; set; } = new List<ClassSession>();

    /// <summary>True when learners may only view the class (no new submissions or attempts).</summary>
    public bool IsLockedOn(DateTime today) => ClassLockRules.IsLocked(LockMode, EndDate, today);
}

public enum ClassLockMode
{
    [Display(Name = "Tự động theo ngày kết thúc")] Auto = 0,
    [Display(Name = "Khoá thủ công")] Locked = 1,
    [Display(Name = "Mở thủ công")] Unlocked = 2
}

/// <summary>The lock rule in one place so EF queries and C# code agree.</summary>
public static class ClassLockRules
{
    public static bool IsLocked(ClassLockMode mode, DateTime endDate, DateTime today) =>
        mode == ClassLockMode.Locked || (mode == ClassLockMode.Auto && today.Date > endDate.Date);
}
