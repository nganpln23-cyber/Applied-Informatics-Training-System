using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.Classes;

public class ClassFilter
{
    public string? Search { get; set; }
    public int? ModuleId { get; set; }
    /// <summary>"open" | "locked" | "" (all).</summary>
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
}

public class ClassListItemViewModel
{
    public int ClassId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int LearnerCount { get; set; }
    public ClassLockMode LockMode { get; set; }
    public bool IsLocked { get; set; }
    public int PendingRemovalRequests { get; set; }
}

public class ClassIndexViewModel
{
    public ClassFilter Filter { get; set; } = new();
    public PaginatedList<ClassListItemViewModel> Classes { get; set; } = null!;
    public List<SelectListItem> Modules { get; set; } = [];
    public bool IsAdmin { get; set; }
}

public class ClassFormViewModel : IValidatableObject
{
    public int? ClassId { get; set; }

    [Display(Name = "Mã lớp"), Required(ErrorMessage = "Vui lòng nhập mã lớp."), StringLength(20, MinimumLength = 2)]
    [RegularExpression(@"^[A-Za-z0-9_.\-]+$", ErrorMessage = "Mã lớp chỉ gồm chữ không dấu, số, dấu chấm, gạch ngang, gạch dưới.")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Tên lớp"), Required(ErrorMessage = "Vui lòng nhập tên lớp."), StringLength(200, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Môn học"), Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn môn học.")]
    public int ModuleId { get; set; }

    [Display(Name = "Giảng viên phụ trách"), Required(ErrorMessage = "Vui lòng chọn giảng viên phụ trách.")]
    public string InstructorId { get; set; } = string.Empty;

    [Display(Name = "Ngày bắt đầu"), DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Display(Name = "Ngày kết thúc"), DataType(DataType.Date)]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(65);

    [Display(Name = "Số buổi"), Range(1, 60, ErrorMessage = "Số buổi từ 1 đến 60.")]
    public int SessionCount { get; set; } = 15;

    [Display(Name = "Các thứ học trong tuần")]
    public List<DayOfWeek> StudyDays { get; set; } = [DayOfWeek.Monday, DayOfWeek.Thursday];

    [Display(Name = "Giờ bắt đầu"), DataType(DataType.Time)]
    public TimeOnly StartTime { get; set; } = new(7, 30);

    [Display(Name = "Giờ kết thúc"), DataType(DataType.Time)]
    public TimeOnly EndTime { get; set; } = new(10, 30);

    [Display(Name = "Phòng học"), StringLength(50)]
    public string? Room { get; set; }

    /// <summary>On edit: rebuild the timetable from the dates above (manual edits of sessions are lost).</summary>
    [Display(Name = "Tạo lại thời khoá biểu")]
    public bool RegenerateSessions { get; set; }

    public List<SelectListItem> Modules { get; set; } = [];
    public List<SelectListItem> Instructors { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate.Date < StartDate.Date)
            yield return new ValidationResult("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.", [nameof(EndDate)]);
        if (StudyDays.Count == 0)
            yield return new ValidationResult("Chọn ít nhất một thứ học trong tuần.", [nameof(StudyDays)]);
        if (EndTime <= StartTime)
            yield return new ValidationResult("Giờ kết thúc phải sau giờ bắt đầu.", [nameof(EndTime)]);
    }
}

public class EnrollmentRowViewModel
{
    public int EnrollmentId { get; set; }
    public string LearnerId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime EnrolledAt { get; set; }
    public bool IsLocked { get; set; }
    public string? LockReason { get; set; }
    public int? PendingRequestId { get; set; }
    public string? PendingReason { get; set; }
}

public class RemovedEnrollmentViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime? DeletedAt { get; set; }
    public string? DeletedByName { get; set; }
    public string? DeleteReason { get; set; }
}

public class SessionRowViewModel
{
    public int SessionId { get; set; }
    public int SessionNumber { get; set; }
    public DateTime Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Room { get; set; }
    public string? Content { get; set; }
}

public class ClassDetailsViewModel
{
    public int ClassId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int SessionCount { get; set; }
    public ClassLockMode LockMode { get; set; }
    public bool IsLocked { get; set; }
    public string? LockReason { get; set; }
    public List<EnrollmentRowViewModel> Learners { get; set; } = [];
    public List<RemovedEnrollmentViewModel> Removed { get; set; } = [];
    public List<SessionRowViewModel> Sessions { get; set; } = [];
    public bool IsAdmin { get; set; }
}

public class SessionEditViewModel
{
    public int SessionId { get; set; }
    public int ClassId { get; set; }
    public int SessionNumber { get; set; }

    [Display(Name = "Ngày học"), DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [Display(Name = "Giờ bắt đầu"), DataType(DataType.Time)]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Giờ kết thúc"), DataType(DataType.Time)]
    public TimeOnly EndTime { get; set; }

    [Display(Name = "Phòng học"), StringLength(50)]
    public string? Room { get; set; }

    [Display(Name = "Nội dung buổi học"), StringLength(200)]
    public string? Content { get; set; }
}

public class RemovalRequestRowViewModel
{
    public int RequestId { get; set; }
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string LearnerName { get; set; } = string.Empty;
    public string LearnerUserName { get; set; } = string.Empty;
    public string RequestedByName { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public RequestStatus Status { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
}

public class RemovalRequestIndexViewModel
{
    public RequestStatus? Status { get; set; }
    public PaginatedList<RemovalRequestRowViewModel> Requests { get; set; } = null!;
}

/// <summary>A class as the learner sees it.</summary>
public class LearnerClassViewModel
{
    public int ClassId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsReadOnly { get; set; }
    public string? ReadOnlyReason { get; set; }
    public SessionRowViewModel? NextSession { get; set; }
    public List<SessionRowViewModel> Sessions { get; set; } = [];
}
