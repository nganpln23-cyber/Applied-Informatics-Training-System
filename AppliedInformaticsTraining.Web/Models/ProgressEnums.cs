using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Where a learning activity came from. Owner: Member 5.</summary>
public enum LearningActivitySource
{
    [Display(Name = "Luyện tập")] Practice = 1,
    [Display(Name = "Bài thi")] Exam = 2,
    [Display(Name = "Thực hành")] Practical = 3
}

/// <summary>Result of one AI assistant request (stored in <see cref="AIUsageLog"/>).</summary>
public enum AIRequestStatus
{
    [Display(Name = "Thành công")] Success = 1,
    /// <summary>The AI was unavailable or refused, so a rule-based answer was returned instead.</summary>
    [Display(Name = "Trả lời dự phòng")] Fallback = 2,
    [Display(Name = "Bị giới hạn")] RateLimited = 3,
    [Display(Name = "Bị từ chối")] Rejected = 4,
    [Display(Name = "Lỗi")] Error = 5
}

/// <summary>AI features that are logged and rate limited.</summary>
public static class AIFeatures
{
    public const string Hint = "Hint";
    public const string Explain = "Explain";
    public const string QuestionDraft = "QuestionDraft";

    public static readonly string[] All = [Hint, Explain, QuestionDraft];
}
