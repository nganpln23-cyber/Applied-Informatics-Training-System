using Microsoft.AspNetCore.Html;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Small inline SVG icon set (stroke icons, 24x24, currentColor) used by the dashboard theme.</summary>
public static class UiIcons
{
    private static readonly Dictionary<string, string> Paths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dashboard"] = "<rect x='3' y='3' width='7' height='9' rx='1.5'/><rect x='14' y='3' width='7' height='5' rx='1.5'/><rect x='14' y='12' width='7' height='9' rx='1.5'/><rect x='3' y='16' width='7' height='5' rx='1.5'/>",
        ["users"] = "<circle cx='9' cy='8' r='3.5'/><path d='M2.5 20c.8-3.6 3.4-5.5 6.5-5.5s5.7 1.9 6.5 5.5'/><path d='M16 4.6a3.4 3.4 0 0 1 0 6.8M18 14.8c2 .7 3.2 2.4 3.6 5.2'/>",
        ["layers"] = "<path d='M12 3 2.5 8 12 13l9.5-5z'/><path d='m2.5 12.5 9.5 5 9.5-5'/><path d='m2.5 16.5 9.5 5 9.5-5'/>",
        ["tag"] = "<path d='M3 12.2V4a1 1 0 0 1 1-1h8.2l8.4 8.4a1.5 1.5 0 0 1 0 2.1l-7.1 7.1a1.5 1.5 0 0 1-2.1 0z'/><circle cx='7.5' cy='7.5' r='1.5'/>",
        ["book"] = "<path d='M4 4.5A1.5 1.5 0 0 1 5.5 3H20v15H5.5A1.5 1.5 0 0 0 4 19.5z'/><path d='M4 19.5A1.5 1.5 0 0 0 5.5 21H20'/><path d='M8 7h8M8 11h6'/>",
        ["clipboard"] = "<rect x='5' y='4' width='14' height='17' rx='2'/><path d='M9 4V3h6v1'/><path d='m9 12 2 2 4-4M9 17h6'/>",
        ["shield"] = "<path d='M12 3 4.5 6v5.5c0 4.6 3.2 8 7.5 9.5 4.3-1.5 7.5-4.9 7.5-9.5V6z'/><path d='m9 12 2 2 4-4'/>",
        ["cpu"] = "<rect x='6' y='6' width='12' height='12' rx='2'/><rect x='9.5' y='9.5' width='5' height='5' rx='1'/><path d='M9 2.5V6M15 2.5V6M9 18v3.5M15 18v3.5M2.5 9H6M2.5 15H6M18 9h3.5M18 15h3.5'/>",
        ["sparkles"] = "<path d='M12 3.5 13.8 9 19 10.5 13.8 12 12 17.5 10.2 12 5 10.5 10.2 9z'/><path d='M19 3v4M17 5h4M5 17v4M3 19h4'/>",
        ["file"] = "<path d='M14 3H6.5A1.5 1.5 0 0 0 5 4.5v15A1.5 1.5 0 0 0 6.5 21h11a1.5 1.5 0 0 0 1.5-1.5V8z'/><path d='M14 3v5h5M8.5 13h7M8.5 17h5'/>",
        ["chart"] = "<path d='M3 3v18h18'/><rect x='7' y='12' width='3' height='6' rx='.6'/><rect x='12' y='8' width='3' height='10' rx='.6'/><rect x='17' y='5' width='3' height='13' rx='.6'/>",
        ["target"] = "<circle cx='12' cy='12' r='9'/><circle cx='12' cy='12' r='5'/><circle cx='12' cy='12' r='1.5'/>",
        ["clock"] = "<circle cx='12' cy='12' r='9'/><path d='M12 7v5l3.5 2'/>",
        ["history"] = "<path d='M3.5 12a8.5 8.5 0 1 0 2.5-6'/><path d='M3 3.5V8h4.5'/><path d='M12 8v4.5l3 1.8'/>",
        ["trending"] = "<path d='m3 17 6-6 4 4 8-8'/><path d='M15 7h6v6'/>",
        ["compass"] = "<circle cx='12' cy='12' r='9'/><path d='m15.5 8.5-2 5-5 2 2-5z'/>",
        ["activity"] = "<path d='M3 12h4l3-8 4 16 3-8h4'/>",
        ["user"] = "<circle cx='12' cy='8' r='4'/><path d='M4 21c1-4 4.2-6 8-6s7 2 8 6'/>",
        ["bell"] = "<path d='M6 16.5V11a6 6 0 0 1 12 0v5.5l1.5 2h-15z'/><path d='M10 21h4'/>",
        ["sun"] = "<circle cx='12' cy='12' r='4'/><path d='M12 2v2.5M12 19.5V22M4.9 4.9l1.8 1.8M17.3 17.3l1.8 1.8M2 12h2.5M19.5 12H22M4.9 19.1l1.8-1.8M17.3 6.7l1.8-1.8'/>",
        ["moon"] = "<path d='M20 14.5A8.5 8.5 0 0 1 9.5 4 8.5 8.5 0 1 0 20 14.5z'/>",
        ["menu"] = "<path d='M4 6h16M4 12h16M4 18h16'/>",
        ["collapse"] = "<rect x='3' y='4' width='18' height='16' rx='2'/><path d='M9 4v16M15 10l-2 2 2 2'/>",
        ["logout"] = "<path d='M15 4h3.5A1.5 1.5 0 0 1 20 5.5v13a1.5 1.5 0 0 1-1.5 1.5H15'/><path d='M10 8l-4 4 4 4M6 12h10'/>",
        ["arrow-right"] = "<path d='M5 12h14M13 6l6 6-6 6'/>",
        ["arrow-left"] = "<path d='M19 12H5M11 6l-6 6 6 6'/>",
        ["school"] = "<path d='M2.5 9 12 4.5 21.5 9 12 13.5z'/><path d='M6 11v5c1.6 1.6 3.7 2.5 6 2.5s4.4-.9 6-2.5v-5'/><path d='M21.5 9v5.5'/>",
        ["calendar"] = "<rect x='3.5' y='5' width='17' height='15.5' rx='2'/><path d='M3.5 10h17M8 3v4M16 3v4'/>",
        ["lock"] = "<rect x='5' y='10.5' width='14' height='10' rx='2'/><path d='M8 10.5V7.5a4 4 0 0 1 8 0v3'/>",
        ["unlock"] = "<rect x='5' y='10.5' width='14' height='10' rx='2'/><path d='M8 10.5V7.5a4 4 0 0 1 7.6-1.7'/>",
        ["inbox"] = "<path d='M3 13.5 5.5 5h13l2.5 8.5V19a1.5 1.5 0 0 1-1.5 1.5h-15A1.5 1.5 0 0 1 3 19z'/><path d='M3 13.5h5l1.5 2.5h5l1.5-2.5h5'/>",
        ["upload"] = "<path d='M12 16V4M7 9l5-5 5 5'/><path d='M4 16v3.5A1.5 1.5 0 0 0 5.5 21h13a1.5 1.5 0 0 0 1.5-1.5V16'/>",
        ["download"] = "<path d='M12 4v12M7 11l5 5 5-5'/><path d='M4 16v3.5A1.5 1.5 0 0 0 5.5 21h13a1.5 1.5 0 0 0 1.5-1.5V16'/>",
        ["chevron"] = "<path d='m9 6 6 6-6 6'/>",
        ["check"] = "<path d='m5 12.5 4.5 4.5L19 7.5'/>",
        ["home"] = "<path d='M3 11 12 3.5 21 11'/><path d='M5.5 9.5V20h13V9.5'/><path d='M10 20v-6h4v6'/>",
        ["puzzle"] = "<path d='M10 3.5h4v2.2a1.8 1.8 0 1 0 3.6 0V3.5H20.5V9h-2.2a1.8 1.8 0 1 0 0 3.6h2.2v7.9H14v-2.2a1.8 1.8 0 1 0-3.6 0v2.2H3.5V14h2.2a1.8 1.8 0 1 0 0-3.6H3.5V3.5z'/>",
        ["zap"] = "<path d='M13 2.5 4.5 13.5H12l-1 8 8.5-11H12z'/>",
        ["trophy"] = "<path d='M8 3.5h8v6a4 4 0 0 1-8 0z'/><path d='M8 5.5H4.5c0 3 1.5 4.5 3.7 4.8M16 5.5h3.5c0 3-1.5 4.5-3.7 4.8'/><path d='M12 13.5V17M8.5 20.5h7l-.8-3.5H9.3z'/>",
    };

    public static IHtmlContent Get(string name, string css = "ui-icon") =>
        new HtmlString(
            $"<svg class=\"{css}\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\" focusable=\"false\">{(Paths.TryGetValue(name, out var p) ? p : Paths["dashboard"])}</svg>");
}

/// <summary>One sidebar link.</summary>
public record NavItem(string Href, string Label, string Icon, string? Section = null);

/// <summary>Sidebar menus for the three role layouts (single place to add a page).</summary>
public static class AppNavigation
{
    /// <summary>Section of the learner entries that are grouped by Office application.</summary>
    public const string LearnerTrees = "Nội dung học";

    public static IReadOnlyList<NavItem> For(string role) => role switch
    {
        AppRoles.Admin =>
        [
            new("/Admin", "Tổng quan", "dashboard", "Tổng quan"),
            new("/Admin/Users", "Người dùng", "users", "Quản lý"),
            new("/Admin/Modules", "Môn học", "layers"),
            new("/Admin/Topics", "Chủ đề", "tag"),
            new("/Admin/Classes", "Lớp học", "school", "Lớp học"),
            new("/Admin/RemovalRequests", "Đề xuất xoá học viên", "inbox"),
            new("/Admin/QuestionBank", "Ngân hàng câu hỏi", "book", "Đánh giá"),
            new("/Admin/Lessons", "Bài học lý thuyết", "book"),
            new("/Admin/StudyGames", "Trò chơi ôn tập", "puzzle"),
            new("/Admin/StudyGames/Leaderboard", "Xếp hạng thi nhanh", "trophy"),
            new("/Admin/PracticalExercises", "Bài thực hành", "file"),
            new("/Admin/PracticeSets", "Đề luyện tập", "layers"),
            new("/Admin/Exams", "Đề thi", "clipboard"),
            new("/Admin/Exams/Reviews", "Duyệt đề thi", "check"),
            new("/Admin/OfficeExams", "Kết quả thi file Office", "upload"),
            new("/Admin/AuditLogs", "Nhật ký hệ thống", "shield", "Hệ thống"),
            new("/Admin/AiUsage", "Sử dụng AI", "cpu"),
        ],
        AppRoles.Instructor =>
        [
            new("/Instructor", "Tổng quan", "dashboard", "Tổng quan"),
            new("/Instructor/Classes", "Lớp của tôi", "school", "Lớp học"),
            new("/Instructor/Questions", "Ngân hàng câu hỏi", "book", "Nội dung"),
            new("/Instructor/AiQuestionDrafts", "Câu hỏi nháp bằng AI", "sparkles"),
            new("/Instructor/Lessons", "Bài học lý thuyết", "book"),
            new("/Instructor/StudyGames", "Trò chơi ôn tập", "puzzle"),
            new("/Instructor/PracticalExercises", "Bài thực hành", "file"),
            new("/Instructor/PracticeSets", "Đề luyện tập", "layers"),
            new("/Instructor/Exams", "Đề thi", "clipboard", "Đánh giá"),
            new("/Instructor/Exams/Reviews", "Đề cần duyệt", "check"),
            new("/Instructor/OfficeExams", "Kết quả thi file Office", "upload"),
            new("/Instructor/Analytics", "Thống kê", "chart"),
            new("/Instructor/StudyGames/Leaderboard", "Xếp hạng thi nhanh", "trophy"),
        ],
        _ =>
        [
            new("/Learner", "Tổng quan", "dashboard", "Tổng quan"),
            new("/MyClasses", "Lớp của tôi", "school"),
            // These three are drawn as trees (Word / Excel / PowerPoint) by the LearnerMenu view component.
            new("/Lessons", "Bài học", "book", LearnerTrees),
            new("/PracticalTask", "Bài thực hành", "file", LearnerTrees),
            new("/StudyGames", "Bài ôn", "puzzle", LearnerTrees),
            new("/Practice", "Luyện tập", "target", "Luyện và thi tổng hợp"),
            new("/Examination", "Thi thử", "clock"),
            new("/OfficeExam", "Thi trên file Office", "upload"),
            new("/QuickQuiz", "Thi nhanh", "zap"),
            new("/Examination/History", "Bài thi của tôi", "history", "Kết quả"),
            new("/Progress", "Tiến độ của tôi", "trending"),
            new("/StudyPlan", "Kế hoạch học", "calendar"),
            new("/Achievements", "Thành tích", "trophy"),
            new("/Progress/Recommended", "Luyện tập gợi ý", "compass"),
            new("/Progress/Activity", "Lịch sử hoạt động", "activity"),
        ]
    };

    /// <summary>The item whose href is the longest prefix of the current path (so /Examination/History beats /Examination).</summary>
    public static NavItem? Active(IReadOnlyList<NavItem> items, string? path)
    {
        path = (path ?? "/").TrimEnd('/');
        if (path.Length == 0) path = "/";
        return items
            .Where(i => path.Equals(i.Href, StringComparison.OrdinalIgnoreCase)
                        || path.StartsWith(i.Href + "/", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i => i.Href.Length)
            .FirstOrDefault();
    }
}
