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
        ["Lesson created"] = "Tạo bài học lý thuyết",
        ["Lesson updated"] = "Sửa bài học lý thuyết",
        ["Lesson deleted"] = "Xoá bài học lý thuyết",
        ["Study game created"] = "Tạo trò chơi ôn tập",
        ["Study game updated"] = "Sửa trò chơi ôn tập",
        ["Study game deleted"] = "Xoá trò chơi ôn tập",
        ["Practice set created"] = "Tạo đề luyện tập",
        ["Practice set updated"] = "Sửa đề luyện tập",
        ["Practice set deleted"] = "Xoá đề luyện tập",
        ["Practice set assigned"] = "Giao đề luyện tập cho lớp",
        ["Practice assignment removed"] = "Gỡ đề luyện tập khỏi lớp",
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
        ["Module created"] = "Tạo môn học",
        ["Module updated"] = "Cập nhật môn học",
        ["Module status changed"] = "Đổi trạng thái môn học",
        ["Module deleted"] = "Xoá môn học",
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
        ["Exam tab hidden"] = "Rời khỏi tab bài thi",
        ["Exam attempt reconnected"] = "Kết nối lại khi đang thi",
        ["Exam attempt submitted"] = "Nộp bài thi",
        ["Exam attempt auto-submitted"] = "Tự nộp bài thi khi hết giờ",
        ["Unhandled error"] = "Lỗi hệ thống",
        ["Class created"] = "Tạo lớp học",
        ["Class updated"] = "Cập nhật lớp học",
        ["Class lock changed"] = "Đổi trạng thái khoá lớp",
        ["Class session updated"] = "Sửa buổi học (TKB)",
        ["Learner enrolled"] = "Thêm học viên vào lớp",
        ["Enrollment lock changed"] = "Khoá / mở học viên trong lớp",
        ["Enrollment removed"] = "Xoá học viên khỏi lớp",
        ["Enrollment removal requested"] = "Đề xuất xoá học viên",
        ["Enrollment removal approved"] = "Duyệt đề xuất xoá học viên",
        ["Enrollment removal rejected"] = "Từ chối đề xuất xoá học viên",
        ["Exam assigned"] = "Giao soạn đề thi",
        ["Exam submitted for review"] = "Gửi duyệt đề thi",
        ["Exam withdrawn"] = "Rút đề thi về nháp",
        ["Exam reviewer assigned"] = "Giao người duyệt đề thay",
        ["Exam approved"] = "Duyệt đề thi",
        ["Exam rejected"] = "Từ chối đề thi",
        ["Exam published"] = "Phát hành đề thi",
        ["Exam unpublished"] = "Gỡ phát hành đề thi",
        ["Exam reopened"] = "Mở lại đề thi để sửa",
    };

    /// <summary>Vietnamese name of an AI feature code (Hint, Explain, QuestionDraft).</summary>
    public static string AiFeature(string? feature) => feature switch
    {
        "Hint" => "Gợi ý",
        "Explain" => "Giải thích",
        "QuestionDraft" => "Soạn câu hỏi nháp",
        _ => feature ?? string.Empty
    };

    /// <summary>"Thứ 2" ... "Chủ nhật".</summary>
    public static string DayOfWeek(System.DayOfWeek day) => day == System.DayOfWeek.Sunday ? "Chủ nhật" : $"Thứ {(int)day + 1}";

    /// <summary>The [Display(Name)] of an enum value, or its name when none is set.</summary>
    public static string ToDisplay(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }
}
