using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>One sitting of an exam done in the Office application. The exam itself is defined in code (OfficeExams).</summary>
public class OfficeExamAttempt
{
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string ExamKey { get; set; } = string.Empty;

    [Required, StringLength(450)]
    public string LearnerId { get; set; } = string.Empty;
    public ApplicationUser? Learner { get; set; }

    public DateTime StartedAt { get; set; }

    /// <summary>Set by the server when the exam starts; the countdown in the browser is only a display.</summary>
    public DateTime DeadlineAt { get; set; }

    /// <summary>Null while the exam is running.</summary>
    public DateTime? SubmittedAt { get; set; }

    public bool IsAutoSubmitted { get; set; }

    /// <summary>0 to 1000.</summary>
    public int Score { get; set; }
    public int CorrectTasks { get; set; }
    public int TotalTasks { get; set; }

    /// <summary>Tasks and their marks as they were on the day of the exam (JSON), so later edits of an exam do not change old results.</summary>
    public string? ResultJson { get; set; }

    public ICollection<OfficeExamFile> Files { get; set; } = [];
}

/// <summary>The file a learner uploaded for one project; a new upload replaces it.</summary>
public class OfficeExamFile
{
    public int Id { get; set; }

    public int AttemptId { get; set; }
    public OfficeExamAttempt? Attempt { get; set; }

    /// <summary>1-based.</summary>
    public int ProjectNumber { get; set; }

    [Required, StringLength(300)]
    public string FilePath { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }
}
