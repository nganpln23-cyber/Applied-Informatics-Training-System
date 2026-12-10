using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Vietnamese display text for roles and enum values shown in the UI.</summary>
public static class ViText
{
    /// <summary>Vietnamese name of a role ("Admin" -> "Quản trị viên").</summary>
    public static string Role(string? role) => role switch
    {
        AppRoles.Admin => "Quản trị viên",
        AppRoles.Instructor => "Giảng viên",
        AppRoles.Learner => "Học viên",
        _ => role ?? string.Empty
    };

    /// <summary>
    /// Vietnamese label of an audit log action. The stored value stays in English so old rows and
    /// the action filter keep working; only the text on screen is translated.
    /// </summary>
    public static string AuditAction(string? action) => action is not null && AuditActionNames.TryGetValue(action, out var vi) ? vi : action ?? string.Empty;

    private static readonly Dictionary<string, string> AuditActionNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Register"] = "Đăng ký tài khoản",
        ["Login succeeded"] = "Đăng nhập thành công",
        ["Login failed"] = "Đăng nhập thất bại",
        ["Login blocked"] = "Đăng nhập bị chặn",
        ["Logout"] = "Đăng xuất",
        ["Profile updated"] = "Cập nhật hồ sơ",
        ["Password changed"] = "Đổi mật khẩu",
        ["Password reset requested"] = "Yêu cầu đặt lại mật khẩu",
        ["Password reset"] = "Đặt lại mật khẩu",
        ["User created"] = "Tạo người dùng",
        ["User updated"] = "Cập nhật người dùng",
        ["User role changed"] = "Đổi vai trò người dùng",
        ["User activated"] = "Kích hoạt người dùng",
        ["User deactivated"] = "Ngừng kích hoạt người dùng",
        ["User unlocked"] = "Mở khoá người dùng",
        ["User password reset (admin)"] = "Quản trị viên đặt lại mật khẩu",
        ["Module created"] = "Tạo học phần",
        ["Module updated"] = "Cập nhật học phần",
        ["Module status changed"] = "Đổi trạng thái học phần",
        ["Module deleted"] = "Xoá học phần",
        ["Topic created"] = "Tạo chủ đề",
        ["Topic updated"] = "Cập nhật chủ đề",
        ["Topic status changed"] = "Đổi trạng thái chủ đề",
        ["Topic deleted"] = "Xoá chủ đề",
        ["Practical exercise created"] = "Tạo bài thực hành",
        ["Practical exercise updated"] = "Cập nhật bài thực hành",
        ["Practical exercise deleted"] = "Xoá bài thực hành",
        ["Practical submission graded"] = "Chấm bài thực hành",
        ["Practical submission re-graded"] = "Chấm lại bài thực hành",
        ["AI question drafts generated"] = "Tạo câu hỏi nháp bằng AI",
        ["AI question drafts saved"] = "Lưu câu hỏi nháp AI",
        ["Exam created"] = "Tạo đề thi",
        ["Exam updated"] = "Cập nhật đề thi",
        ["Exam publish status changed"] = "Đổi trạng thái xuất bản đề thi",
        ["Exam deleted"] = "Xoá đề thi",
        ["Exam attempt started"] = "Bắt đầu làm bài thi",
        ["Exam attempt submitted"] = "Nộp bài thi",
        ["Exam attempt auto-submitted"] = "Tự nộp bài thi khi hết giờ",
        ["Unhandled error"] = "Lỗi hệ thống",
    };

    /// <summary>Vietnamese name of an AI feature code (Hint, Explain, QuestionDraft).</summary>
    public static string AiFeature(string? feature) => feature switch
    {
        "Hint" => "Gợi ý",
        "Explain" => "Giải thích",
        "QuestionDraft" => "Soạn câu hỏi nháp",
        _ => feature ?? string.Empty
    };

    /// <summary>The [Display(Name)] of an enum value, or its name when none is set.</summary>
    public static string ToDisplay(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }
}
