using System.Text.Json;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>
/// Demo theory lessons (GĐ11): a few slide lessons for Word, Excel and PowerPoint, with the illustrations in
/// wwwroot/images/lessons. Runs only while there is no lesson at all.
/// </summary>
public static class LessonSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        if (await db.Lessons.AnyAsync()) return;
        var author = await userManager.FindByNameAsync("instructor1") ?? await userManager.FindByNameAsync("admin");
        if (author is null) return;

        var modules = await db.Modules.Include(m => m.Topics).Where(m => m.IsActive).ToListAsync();
        Topic? First(params string[] keys) => modules
            .FirstOrDefault(m => keys.Any(k => m.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))?
            .Topics.Where(t => t.IsActive).OrderBy(t => t.DisplayOrder).FirstOrDefault();

        var word = First("Word");
        var excel = First("Spreadsheet", "Excel");
        var ppt = First("Presentation", "PowerPoint");
        var lessons = new List<Lesson>();

        if (word != null)
        {
            lessons.Add(New(word, 1, "Định dạng văn bản cơ bản", "Font chữ, căn lề, giãn dòng – ba thao tác dùng nhiều nhất trong Word.",
                ("Vì sao cần định dạng?", D(P("Văn bản được định dạng tốt giúp người đọc "), B("nắm ý nhanh hơn"), P(" và trông chuyên nghiệp hơn.\n"),
                    Li("Tiêu đề nổi bật: cỡ chữ lớn, in đậm, căn giữa"), Li("Thân bài: căn đều hai bên, giãn dòng 1.5"), Li("Thống nhất một font cho toàn văn bản"))),
                ("Nhóm lệnh Font và Paragraph", D(Img("/images/lessons/word-format.png"),
                    P("Nhóm "), B("Font"), P(" (thẻ Home): in đậm Ctrl+B, nghiêng Ctrl+I, gạch chân Ctrl+U.\n"),
                    P("Nhóm "), B("Paragraph"), P(": căn trái Ctrl+L, giữa Ctrl+E, phải Ctrl+R, đều hai bên Ctrl+J.\n"))),
                ("Thực hành nhanh", D(H("Các bước"), Ol("Bôi đen tiêu đề → Ctrl+E, Ctrl+B, cỡ chữ 16"), Ol("Bôi đen thân bài → Ctrl+J"),
                    Ol("Paragraph → Line spacing → 1.5"), Ol("Paragraph → Special → First line 1 cm"),
                    P("Mẹo: dùng "), B("Format Painter"), P(" (chổi quét) để sao chép định dạng sang đoạn khác.\n")))));
        }
        if (excel != null)
        {
            lessons.Add(New(excel, 1, "Hàm SUM, AVERAGE và địa chỉ ô", "Tính tổng, trung bình và hiểu vì sao công thức tự đổi khi kéo xuống.",
                ("Công thức trong Excel", D(P("Mọi công thức bắt đầu bằng dấu "), B("="), P(". Ví dụ "), Code("=C2+D2+E2"), P(" cộng ba ô.\n"),
                    Li("Ô được gọi bằng cột + dòng: C2 là cột C, dòng 2"), Li("Vùng ô viết bằng dấu hai chấm: C2:E2"))),
                ("Hàm SUM", D(Img("/images/lessons/excel-sum.png"), P("Cú pháp: "), Code("=SUM(vùng)"), P(". Ví dụ "), Code("=SUM(C2:E2)"),
                    P(" cho kết quả 23. Gõ xong ở F2, kéo nút vuông ở góc ô xuống để tính cho các dòng còn lại.\n"))),
                ("Hàm AVERAGE và ROUND", D(P("Trung bình: "), Code("=AVERAGE(C2:E2)"), P(" → 7.6666…\n"),
                    P("Làm tròn 2 chữ số: "), Code("=ROUND(AVERAGE(C2:E2),2)"), P(" → 7.67\n"),
                    P("Máy dùng tiếng Việt có thể phải gõ dấu chấm phẩy: "), Code("=ROUND(AVERAGE(C2:E2);2)"), P("\n"))),
                ("Địa chỉ tương đối và tuyệt đối", D(Li("Tương đối (C2): đổi theo khi kéo công thức"), Li("Tuyệt đối ($C$2): giữ nguyên – dùng cho ô hằng số như thuế suất, đơn giá"),
                    P("Nhấn "), B("F4"), P(" khi đang gõ địa chỉ ô để chuyển nhanh giữa các kiểu.\n")))));
            lessons.Add(New(excel, 2, "Hàm IF – để bảng tính tự ra quyết định", "Xếp loại Đạt / Không đạt và IF lồng nhau.",
                ("Hàm IF hoạt động thế nào", D(Img("/images/lessons/excel-if.png"), P("IF kiểm tra một điều kiện rồi trả về một trong hai giá trị.\n"))),
                ("IF lồng nhau", D(P("Xếp loại 4 mức: "), Code("=IF(B2>=8,\"Giỏi\",IF(B2>=6.5,\"Khá\",IF(B2>=5,\"TB\",\"Yếu\")))"), P("\n"),
                    Li("Excel kiểm tra lần lượt từ trái sang phải, gặp điều kiện đúng đầu tiên thì dừng"), Li("Đặt điều kiện cao nhất trước"))),
                ("Lỗi hay gặp", D(Li("Quên dấu nháy kép quanh chữ: \"Đạt\""), Li("Thiếu dấu ngoặc đóng khi lồng nhiều IF"), Li("Viết 5<=B2 ngược chiều làm sai kết quả")))));
        }
        if (ppt != null)
        {
            lessons.Add(New(ppt, 1, "Bố cục slide hiệu quả", "Chọn layout, giới hạn chữ và sắp xếp ý cho bài thuyết trình.",
                ("Chọn layout phù hợp", D(Img("/images/lessons/ppt-layout.png"), P("Thẻ Home → "), B("Layout"), P(": Title Slide cho trang bìa, Title and Content cho nội dung.\n"))),
                ("Quy tắc 6 x 6", D(Li("Không quá 6 dòng mỗi slide"), Li("Không quá 6 từ mỗi dòng (gợi ý)"), Li("Chữ nội dung từ 24pt trở lên"))),
                ("Trước khi trình chiếu", D(Ol("Kiểm tra chính tả (F7)"), Ol("Xem thử bằng Slide Show → From Beginning (F5)"), Ol("Đặt hiệu ứng chuyển trang thống nhất")))));
        }

        if (lessons.Count == 0) return;
        foreach (var l in lessons) l.CreatedById = author.Id;
        db.Lessons.AddRange(lessons);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} demo theory lessons.", lessons.Count);
    }

    // ---- tiny Quill Delta builder ----
    private sealed record Op(object Insert, Dictionary<string, object>? Attributes = null);

    private static Op[] P(string text) => [new(text)];
    private static Op[] B(string text) => [new(text, new() { ["bold"] = true })];
    private static Op[] Code(string text) => [new(text, new() { ["background"] = "#eef2ff", ["color"] = "#4338ca" })];
    private static Op[] H(string text) => [new(text), new("\n", new() { ["header"] = 3 })];
    private static Op[] Li(string text) => [new(text), new("\n", new() { ["list"] = "bullet" })];
    private static Op[] Ol(string text) => [new(text), new("\n", new() { ["list"] = "ordered" })];
    private static Op[] Img(string src) => [new(new Dictionary<string, string> { ["image"] = src }), new("\n")];

    private static string D(params Op[][] parts)
    {
        var ops = parts.SelectMany(p => p).Select(o => o.Attributes is null
            ? (object)new { insert = o.Insert }
            : new { insert = o.Insert, attributes = o.Attributes });
        return JsonSerializer.Serialize(new { ops });
    }

    private static Lesson New(Topic topic, int order, string title, string summary, params (string Title, string Content)[] slides) => new()
    {
        TopicId = topic.TopicId,
        Title = title,
        Summary = summary,
        DisplayOrder = order,
        IsPublished = true,
        Slides = slides.Select((s, i) => new LessonSlide { DisplayOrder = i + 1, Title = s.Title, Content = s.Content }).ToList()
    };
}
