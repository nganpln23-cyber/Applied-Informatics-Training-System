using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>
/// Demo review games (GĐ12): one game of each type for Word, Excel and PowerPoint. Runs only while there is no game at all.
/// </summary>
public static class StudyGameSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        if (await db.StudyGames.AnyAsync()) return;
        var author = await userManager.FindByNameAsync("instructor1") ?? await userManager.FindByNameAsync("admin");
        if (author is null) return;

        var modules = await db.Modules.Include(m => m.Topics).Where(m => m.IsActive).ToListAsync();
        Topic? First(params string[] keys) => modules
            .FirstOrDefault(m => keys.Any(k => m.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))?
            .Topics.Where(t => t.IsActive).OrderBy(t => t.DisplayOrder).FirstOrDefault();

        var word = First("Word");
        var excel = First("Spreadsheet", "Excel");
        var ppt = First("Presentation", "PowerPoint");
        var games = new List<StudyGame>();

        if (word != null)
        {
            games.Add(New(word, StudyGameType.Flashcard, "Phím tắt Word cần nhớ", "Lật thẻ, tự đánh giá đã nhớ hay chưa.",
                ("Ctrl + B", "In đậm"), ("Ctrl + I", "In nghiêng"), ("Ctrl + U", "Gạch chân"), ("Ctrl + E", "Căn giữa"),
                ("Ctrl + J", "Căn đều hai bên"), ("Ctrl + Z", "Hoàn tác thao tác vừa làm")));
            games.Add(New(word, StudyGameType.TrueFalse, "Đúng hay sai: định dạng văn bản", null,
                ("Ctrl + E dùng để căn giữa đoạn văn.", "true"), ("Format Painter dùng để xoá định dạng.", "false|Format Painter sao chép định dạng sang đoạn khác."),
                ("Giãn dòng 1.5 được chỉnh trong nhóm Paragraph.", "true"), ("Ctrl + R căn trái đoạn văn.", "false|Ctrl + R căn phải; căn trái là Ctrl + L.")));
            games.Add(New(word, StudyGameType.Ordering, "Các bước định dạng tiêu đề", "Sắp xếp theo đúng thứ tự thực hiện.",
                ("Bôi đen dòng tiêu đề", null), ("Nhấn Ctrl + E để căn giữa", null), ("Nhấn Ctrl + B để in đậm", null), ("Chọn cỡ chữ 16", null)));
        }
        if (excel != null)
        {
            games.Add(New(excel, StudyGameType.Matching, "Ghép hàm Excel với công dụng", null,
                ("SUM", "Tính tổng"), ("AVERAGE", "Tính trung bình"), ("MAX", "Giá trị lớn nhất"), ("MIN", "Giá trị nhỏ nhất"), ("IF", "Trả kết quả theo điều kiện")));
            games.Add(New(excel, StudyGameType.FillBlank, "Điền công thức còn thiếu", "Gõ đúng tên hàm hoặc ký hiệu vào chỗ trống.",
                ("Mọi công thức trong Excel bắt đầu bằng dấu ___", "="), ("Hàm ___ tính tổng một vùng ô.", "SUM"),
                ("Địa chỉ ô tuyệt đối của C2 viết là ___", "$C$2"), ("Phím ___ chuyển nhanh giữa các kiểu địa chỉ ô.", "F4")));
        }
        if (ppt != null)
        {
            games.Add(New(ppt, StudyGameType.TrueFalse, "Đúng hay sai: thiết kế slide", null,
                ("Nên đặt càng nhiều chữ trên một slide càng tốt.", "false|Theo quy tắc 6 x 6, mỗi slide không quá 6 dòng."),
                ("F5 trình chiếu từ slide đầu tiên.", "true"), ("Title Slide là layout dành cho trang bìa.", "true")));
        }

        if (games.Count == 0) return;
        foreach (var g in games) g.CreatedById = author.Id;
        db.StudyGames.AddRange(games);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} demo review games.", games.Count);
    }

    /// <summary>
    /// Quick quiz needs at least 5 published single-choice questions per topic. Adds a few demo questions to the first
    /// Word and Excel topics while they have fewer (demo data only, never touches existing questions).
    /// </summary>
    public static async Task SeedQuizQuestionsAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        var author = await userManager.FindByNameAsync("instructor1") ?? await userManager.FindByNameAsync("admin");
        if (author is null) return;
        var modules = await db.Modules.Include(m => m.Topics).Where(m => m.IsActive).ToListAsync();
        Topic? First(params string[] keys) => modules
            .FirstOrDefault(m => keys.Any(k => m.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))?
            .Topics.Where(t => t.IsActive).OrderBy(t => t.DisplayOrder).FirstOrDefault();

        var sets = new List<(Topic? Topic, (string Q, string Right, string[] Wrong)[] Items)>
        {
            (First("Word"), [
                ("Phím tắt nào dùng để in đậm chữ trong Word?", "Ctrl + B", ["Ctrl + I", "Ctrl + U", "Ctrl + D"]),
                ("Phím tắt nào căn giữa đoạn văn?", "Ctrl + E", ["Ctrl + L", "Ctrl + R", "Ctrl + J"]),
                ("Công cụ nào sao chép định dạng từ đoạn này sang đoạn khác?", "Format Painter", ["Clear Formatting", "Styles", "Find and Replace"]),
                ("Giãn dòng (Line spacing) nằm trong nhóm lệnh nào?", "Paragraph", ["Font", "Styles", "Editing"]),
                ("Phím tắt nào căn đều hai bên?", "Ctrl + J", ["Ctrl + E", "Ctrl + R", "Ctrl + T"]),
                ("Phím tắt nào in nghiêng chữ?", "Ctrl + I", ["Ctrl + B", "Ctrl + K", "Ctrl + N"]),
            ]),
            (First("Spreadsheet", "Excel"), [
                ("Công thức trong Excel bắt đầu bằng ký tự nào?", "=", ["#", "@", "$"]),
                ("Hàm nào tính tổng vùng C2:E2?", "=SUM(C2:E2)", ["=TOTAL(C2:E2)", "=ADD(C2:E2)", "=COUNT(C2:E2)"]),
                ("Địa chỉ tuyệt đối của ô C2 là?", "$C$2", ["C$2", "#C2", "C2!"]),
                ("Hàm nào tính trung bình cộng?", "AVERAGE", ["MEAN", "MEDIAN", "AVG"]),
                ("Phím nào chuyển nhanh giữa các kiểu địa chỉ ô khi gõ công thức?", "F4", ["F2", "F5", "F9"]),
                ("Hàm nào làm tròn số đến số chữ số chỉ định?", "ROUND", ["INT", "TRUNC", "FIXED"]),
            ])
        };

        var added = 0;
        foreach (var (topic, items) in sets)
        {
            if (topic is null) continue;
            var have = await db.Questions.CountAsync(q => q.TopicId == topic.TopicId && q.IsPublished && q.QuestionType == QuestionType.SingleChoice);
            if (have >= 5) continue;
            foreach (var (q, right, wrong) in items)
            {
                if (await db.Questions.AnyAsync(x => x.TopicId == topic.TopicId && x.Content == q)) continue;
                var question = new Question
                {
                    TopicId = topic.TopicId, Content = q, Difficulty = QuestionDifficulty.Easy, QuestionType = QuestionType.SingleChoice,
                    IsPublished = true, CreatedById = author.Id
                };
                question.AnswerOptions.Add(new AnswerOption { Content = right, IsCorrect = true, DisplayOrder = 1 });
                for (var i = 0; i < wrong.Length; i++) question.AnswerOptions.Add(new AnswerOption { Content = wrong[i], DisplayOrder = i + 2 });
                db.Questions.Add(question);
                added++;
            }
        }
        if (added == 0) return;
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} demo quick quiz questions.", added);
    }

    /// <summary>Answer of a true/false item: "true" / "false", optionally "|explanation".</summary>
    private static StudyGame New(Topic topic, StudyGameType type, string title, string? description, params (string Prompt, string? Answer)[] items) => new()
    {
        TopicId = topic.TopicId,
        Type = type,
        Title = title,
        Description = description,
        IsPublished = true,
        Items = items.Select((it, i) =>
        {
            var item = new StudyGameItem { DisplayOrder = i + 1, Prompt = it.Prompt, Answer = it.Answer };
            if (type == StudyGameType.TrueFalse)
            {
                var parts = (it.Answer ?? "false").Split('|', 2);
                item.IsTrue = parts[0] == "true";
                item.Answer = parts.Length > 1 ? parts[1] : null;
            }
            return item;
        }).ToList()
    };
}
