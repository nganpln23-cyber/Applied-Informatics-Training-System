using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>One learner's attempt at an exam (Member 3). Timing is always checked on the server.</summary>
public class ExamAttempt
{
    public int AttemptId { get; set; }

    public int ExamId { get; set; }

    public Exam? Exam { get; set; }

    [Required]
    public string LearnerId { get; set; } = string.Empty;

    public ApplicationUser? Learner { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>StartedAt + exam duration, fixed when the attempt starts so later exam edits do not change it.</summary>
    public DateTime ExpiresAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public ExamAttemptStatus Status { get; set; } = ExamAttemptStatus.InProgress;

    /// <summary>Snapshot of the exam settings at start time.</summary>
    public int DurationMinutes { get; set; }

    public decimal PassScore { get; set; }

    public int TotalQuestions { get; set; }

    public int? CorrectCount { get; set; }

    /// <summary>Percentage 0-100, set when graded.</summary>
    public decimal? Score { get; set; }

    public bool? IsPassed { get; set; }

    /// <summary>Integrity signal only (not proof of cheating): how often the exam tab was hidden.</summary>
    public int TabSwitchCount { get; set; }

    public ICollection<AttemptQuestion> Questions { get; set; } = new List<AttemptQuestion>();

    public int DurationSeconds =>
        (int)Math.Max(0, ((SubmittedAt ?? DateTime.UtcNow) - StartedAt).TotalSeconds);
}
