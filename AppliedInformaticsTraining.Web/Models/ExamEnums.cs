using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Lifecycle of one exam attempt. Owner: Member 3.</summary>
public enum ExamAttemptStatus
{
    /// <summary>The learner is taking the exam. Only one per learner and exam (filtered unique index).</summary>
    [Display(Name = "Đang làm")] InProgress = 1,
    /// <summary>The learner submitted before the time ran out.</summary>
    [Display(Name = "Đã nộp")] Submitted = 2,
    /// <summary>The server submitted the attempt because the time ran out.</summary>
    [Display(Name = "Tự nộp khi hết giờ")] AutoSubmitted = 3
}

/// <summary>
/// Approval workflow of an exam (B5): Nháp → Chờ duyệt → Đã duyệt / Bị từ chối → Đã phát hành.
/// A rejected exam can be edited and submitted again. Only an approved exam can be published (by an Admin).
/// </summary>
public enum ExamStatus
{
    [Display(Name = "Nháp")] Draft = 0,
    [Display(Name = "Chờ duyệt")] PendingReview = 1,
    [Display(Name = "Đã duyệt")] Approved = 2,
    [Display(Name = "Bị từ chối")] Rejected = 3,
    [Display(Name = "Đã phát hành")] Published = 4
}

/// <summary>How the questions of an exam are chosen.</summary>
public enum ExamSelectionMode
{
    /// <summary>Random questions per attempt, following the topic / difficulty matrix.</summary>
    [Display(Name = "Ngẫu nhiên theo chủ đề")] Random = 0,
    /// <summary>A fixed list of questions picked by hand from the bank.</summary>
    [Display(Name = "Chọn câu thủ công")] Manual = 1
}

/// <summary>One step of the exam approval history.</summary>
public enum ExamReviewAction
{
    [Display(Name = "Tạo đề")] Created = 1,
    [Display(Name = "Giao soạn đề")] Assigned = 2,
    [Display(Name = "Gửi duyệt")] Submitted = 3,
    [Display(Name = "Giao người duyệt thay")] ReviewerAssigned = 4,
    [Display(Name = "Duyệt")] Approved = 5,
    [Display(Name = "Từ chối")] Rejected = 6,
    [Display(Name = "Phát hành")] Published = 7,
    [Display(Name = "Gỡ phát hành")] Unpublished = 8,
    [Display(Name = "Mở lại để sửa")] Reopened = 9,
    [Display(Name = "Rút lại")] Withdrawn = 10,
    [Display(Name = "Sửa nội dung")] Edited = 11
}
