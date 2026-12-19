using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Html;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>
/// Coloured status badges used on every page, so one status always has the same colour:
/// green = open / approved / published, amber = waiting, red = locked / rejected, grey = draft / inactive.
/// </summary>
public static class StatusBadges
{
    // Escapes only HTML-significant characters so Vietnamese text stays readable in the page source.
    private static string Escape(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");

    private static IHtmlContent Badge(string css, string text, string? title = null) =>
        new HtmlString($"<span class=\"badge-soft {css}\"{(title is null ? "" : $" title=\"{Escape(title)}\"")}>{Escape(text)}</span>");

    /// <summary>Lock state of a class.</summary>
    public static IHtmlContent ClassLock(bool isLocked, ClassLockMode mode, string? reason = null) =>
        isLocked
            ? Badge("badge-locked", mode == ClassLockMode.Locked ? "Đã khoá" : "Đã kết thúc (khoá)", reason)
            : Badge("badge-active", mode == ClassLockMode.Unlocked ? "Đang mở (mở thủ công)" : "Đang mở", reason);

    /// <summary>Lock state of one learner in a class.</summary>
    public static IHtmlContent EnrollmentLock(bool isLocked, string? reason = null) =>
        isLocked ? Badge("badge-locked", "Bị khoá", reason) : Badge("badge-active", "Hoạt động");

    public static IHtmlContent Request(RequestStatus status) => status switch
    {
        RequestStatus.Pending => Badge("badge-warn", "Chờ duyệt"),
        RequestStatus.Approved => Badge("badge-active", "Đã duyệt"),
        _ => Badge("badge-locked", "Bị từ chối")
    };

    /// <summary>Approval status of an exam (B5). Published uses the strong "info" colour so it stands out from "approved".</summary>
    public static IHtmlContent Exam(ExamStatus status) => status switch
    {
        ExamStatus.Draft => Badge("badge-inactive", "Nháp"),
        ExamStatus.PendingReview => Badge("badge-warn", "Chờ duyệt"),
        ExamStatus.Approved => Badge("badge-active", "Đã duyệt"),
        ExamStatus.Rejected => Badge("badge-locked", "Bị từ chối"),
        _ => Badge("badge-published", "Đã phát hành")
    };
}
