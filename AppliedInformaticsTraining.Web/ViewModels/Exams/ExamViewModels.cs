using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.Exams;

// ---------------- Instructor / Admin: exam configuration and approval (B5) ----------------

public class ExamListFilter
{
    public string? Search { get; set; }
    public ExamStatus? Status { get; set; }
    public int Page { get; set; } = 1;
}

public record ExamListItemViewModel(int ExamId, string Title, int DurationMinutes, int QuestionCount, decimal PassScore,
    ExamStatus Status, ExamSelectionMode SelectionMode, int RuleCount, int AttemptCount, string CreatedBy,
    string? AssignedTo, string? Reviewer, DateTime CreatedAt, DateTime? DueDate, bool HasAttachment);

public class ExamRuleInput
{
    [Display(Name = "Chủ đề")]
    [Range(1, int.MaxValue, ErrorMessage = "Hãy chọn chủ đề.")]
    public int TopicId { get; set; }

    [Display(Name = "Độ khó")]
    public QuestionDifficulty? Difficulty { get; set; }

    [Display(Name = "Câu hỏi")]
    [Range(1, 200, ErrorMessage = "Mỗi dòng cần từ 1 đến 200 câu.")]
    public int QuestionCount { get; set; } = 1;
}

public record TopicOption(int TopicId, string Name, TopicAvailabilityItem Available);

public record TopicAvailabilityItem(int Easy, int Medium, int Hard)
{
    public int Total => Easy + Medium + Hard;
}

/// <summary>A published question that can be picked by hand (manual selection mode).</summary>
public record QuestionPickItem(int QuestionId, int TopicId, string TopicName, string Content, QuestionDifficulty Difficulty);

public class ExamFormViewModel
{
    public int? ExamId { get; set; }

    [Display(Name = "Tên đề thi")]
    [Required(ErrorMessage = "Vui lòng nhập tên đề thi."), StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Mô tả")]
    [StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "Thời lượng (phút)")]
    [Range(1, 240, ErrorMessage = "Thời lượng phải từ 1 đến 240 phút.")]
    public int DurationMinutes { get; set; } = 30;

    [Display(Name = "Điểm đạt (%)")]
    [Range(0, 100, ErrorMessage = "Điểm đạt phải từ 0 đến 100.")]
    public decimal PassScore { get; set; } = 50;

    [Display(Name = "Số lượt tối đa")]
    [Range(1, 50, ErrorMessage = "Số lượt tối đa phải từ 1 đến 50 (để trống nếu không giới hạn).")]
    public int? MaxAttempts { get; set; }

    [Display(Name = "Xáo trộn câu hỏi")]
    public bool ShuffleQuestions { get; set; } = true;

    [Display(Name = "Xáo trộn đáp án")]
    public bool ShuffleOptions { get; set; } = true;

    [Display(Name = "Hiện đáp án đúng sau khi nộp")]
    public bool ShowAnswersAfterSubmit { get; set; } = true;

    [Display(Name = "Cách chọn câu hỏi")]
    public ExamSelectionMode SelectionMode { get; set; } = ExamSelectionMode.Random;

    public List<ExamRuleInput> Rules { get; set; } = [new()];

    /// <summary>Manual mode: the questions picked from the bank.</summary>
    public List<int> QuestionIds { get; set; } = [];

    /// <summary>"Upload đề": optional PDF / DOCX attachment.</summary>
    [Display(Name = "Tệp đề (PDF / DOCX)")]
    public IFormFile? Attachment { get; set; }

    [Display(Name = "Xoá tệp đề hiện tại")]
    public bool RemoveAttachment { get; set; }

    /// <summary>Clicked "Lưu và gửi duyệt" instead of "Lưu nháp".</summary>
    public bool SubmitForReview { get; set; }

    // Display only (not posted back)
    public ExamStatus Status { get; set; } = ExamStatus.Draft;
    public string? RejectReason { get; set; }
    public string? AssignmentNote { get; set; }
    public DateTime? DueDate { get; set; }
    public string? CurrentAttachmentName { get; set; }
    public IReadOnlyList<TopicOption> Topics { get; set; } = [];
    public IReadOnlyList<QuestionPickItem> QuestionBank { get; set; } = [];
    public int AttemptCount { get; set; }

    public int TotalQuestions => SelectionMode == ExamSelectionMode.Manual ? QuestionIds.Count : Rules.Sum(r => r.QuestionCount);
}

/// <summary>Way 1 of B5: an Admin assigns an instructor to prepare an exam.</summary>
public class ExamAssignViewModel
{
    [Display(Name = "Tên đề thi")]
    [Required(ErrorMessage = "Vui lòng nhập tên đề thi."), StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Mô tả")]
    [StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "Giảng viên soạn đề")]
    [Required(ErrorMessage = "Hãy chọn giảng viên.")]
    public string AssignedToId { get; set; } = string.Empty;

    [Display(Name = "Hạn nộp đề")]
    [DataType(DataType.Date)]
    public DateTime? DueDate { get; set; }

    [Display(Name = "Yêu cầu / ghi chú")]
    [StringLength(1000)]
    public string? Note { get; set; }

    public IReadOnlyList<SelectListItem> Instructors { get; set; } = [];
}

public record ExamHistoryRow(DateTime At, ExamReviewAction Action, ExamStatus FromStatus, ExamStatus ToStatus, string Actor,
    string? TargetUser, string? Note);

public record ExamClassOption(int ClassId, string Code, string Name, bool IsLocked, bool Selected);

public record ExamQuestionRow(int Number, int QuestionId, string TopicName, string Content, QuestionDifficulty Difficulty);

public record ExamRuleRow(string TopicName, QuestionDifficulty? Difficulty, int QuestionCount);

/// <summary>What the current user may do with the exam (computed by the service, enforced again on every POST).</summary>
public record ExamPermissions(bool CanEdit, bool CanSubmit, bool CanWithdraw, bool CanReview, bool CanAssignReviewer,
    bool CanPublish, bool CanUnpublish, bool CanReopen, bool CanDelete, string? ReviewBlockedReason);

public class ExamDetailsViewModel
{
    public int ExamId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int DurationMinutes { get; init; }
    public int QuestionCount { get; init; }
    public decimal PassScore { get; init; }
    public int? MaxAttempts { get; init; }
    public ExamStatus Status { get; init; }
    public ExamSelectionMode SelectionMode { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string? AssignedTo { get; init; }
    public string? AssignmentNote { get; init; }
    public DateTime? DueDate { get; init; }
    public string? Reviewer { get; init; }
    public string? ReviewerId { get; init; }
    public string? ReviewedBy { get; init; }
    public DateTime? ReviewedAt { get; init; }
    public string? RejectReason { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public DateTime? PublishedAt { get; init; }
    public string? AttachmentName { get; init; }
    public int AttemptCount { get; init; }
    public bool IsAdmin { get; init; }
    public IReadOnlyList<ExamRuleRow> Rules { get; init; } = [];
    public IReadOnlyList<ExamQuestionRow> Questions { get; init; } = [];
    public IReadOnlyList<ExamHistoryRow> History { get; init; } = [];
    public IReadOnlyList<string> PublishedClasses { get; init; } = [];
    public IReadOnlyList<ExamClassOption> ClassOptions { get; init; } = [];
    public IReadOnlyList<SelectListItem> ReviewerOptions { get; init; } = [];
    public ExamPermissions Can { get; init; } = new(false, false, false, false, false, false, false, false, false, null);
}

// ---------------- Learner: exams, taking, results ----------------

public class ExamCardViewModel
{
    public int ExamId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int DurationMinutes { get; init; }
    public int QuestionCount { get; init; }
    public decimal PassScore { get; init; }
    public int? MaxAttempts { get; init; }
    public int AttemptsUsed { get; init; }
    public decimal? BestScore { get; init; }
    public bool EverPassed { get; init; }
    public int? ActiveAttemptId { get; init; }
    public DateTime? ActiveExpiresAt { get; init; }
    public IReadOnlyList<string> Topics { get; init; } = [];

    /// <summary>All classes the exam is published to are locked for this learner: results only, no new attempt.</summary>
    public bool IsReadOnly { get; init; }

    public IReadOnlyList<string> ClassCodes { get; init; } = [];

    public bool AttemptsLeft => MaxAttempts is null || AttemptsUsed < MaxAttempts;
}

public record TakeOptionViewModel(int OptionId, string Content);

public record TakeQuestionViewModel(int AttemptQuestionId, int Number, string Content, string? ImagePath,
    QuestionType QuestionType, IReadOnlyList<TakeOptionViewModel> Options, IReadOnlyList<int> SelectedOptionIds, int TimeSpentSeconds = 0);

public class ExamTakeViewModel
{
    public int AttemptId { get; init; }
    public int ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public DateTime StartedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public int RemainingSeconds { get; init; }
    public int AutoSaveSeconds { get; init; }
    public decimal PassScore { get; init; }
    public bool IsFinished { get; init; }
    public IReadOnlyList<TakeQuestionViewModel> Questions { get; init; } = [];
}

public record ReviewOptionViewModel(int OptionId, string Content, bool IsCorrect, bool IsSelected);

public record ReviewQuestionViewModel(int Number, int QuestionId, string Content, string? ImagePath, QuestionType QuestionType,
    QuestionDifficulty Difficulty, string? Explanation, bool IsCorrect, bool Answered, IReadOnlyList<ReviewOptionViewModel> Options);

public class AttemptReviewViewModel
{
    public int AttemptId { get; init; }
    public int ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public string LearnerName { get; init; } = string.Empty;
    public string? LearnerEmail { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public ExamAttemptStatus Status { get; init; }
    public int DurationSeconds { get; init; }
    public int TotalQuestions { get; init; }
    public int CorrectCount { get; init; }
    public decimal Score { get; init; }
    public decimal PassScore { get; init; }
    public bool IsPassed { get; init; }
    public int TabSwitchCount { get; init; }
    /// <summary>False when the exam hides correct answers from learners after submission (staff always see them).</summary>
    public bool ShowAnswers { get; init; }
    public bool ForStaff { get; init; }
    public IReadOnlyList<ReviewQuestionViewModel> Questions { get; init; } = [];
}

public class AttemptListFilter
{
    public int? ExamId { get; set; }
    public ExamAttemptStatus? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public record AttemptRowViewModel(int AttemptId, int ExamId, string ExamTitle, string LearnerName, DateTime StartedAt,
    DateTime? SubmittedAt, ExamAttemptStatus Status, int DurationSeconds, int TotalQuestions, int? CorrectCount,
    decimal? Score, bool? IsPassed, int TabSwitchCount);

public class AttemptHistoryViewModel
{
    public AttemptListFilter Filter { get; init; } = new();
    public PaginatedList<AttemptRowViewModel> Items { get; init; } = new([], 0, 1, 15);
    public IReadOnlyList<(int ExamId, string Title)> Exams { get; init; } = [];
}

public class ExamAttemptsViewModel
{
    public int ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public decimal PassScore { get; init; }
    public AttemptListFilter Filter { get; init; } = new();
    public PaginatedList<AttemptRowViewModel> Items { get; init; } = new([], 0, 1, 15);
    public int Graded { get; init; }
    public decimal? AverageScore { get; init; }
    public double? PassRate { get; init; }
    public int InProgress { get; init; }
}

public static class ExamDisplay
{
    public static string Duration(int seconds) =>
        seconds >= 3600 ? $"{seconds / 3600}h {seconds % 3600 / 60:00}m" : $"{seconds / 60}m {seconds % 60:00}s";

    public static string StatusText(ExamAttemptStatus status) => status switch
    {
        ExamAttemptStatus.InProgress => "Đang làm",
        ExamAttemptStatus.Submitted => "Đã nộp",
        ExamAttemptStatus.AutoSubmitted => "Tự nộp (hết giờ)",
        _ => status.ToString()
    };

    public static string DifficultyText(QuestionDifficulty? d) => d?.ToDisplay() ?? "Bất kỳ";
}
