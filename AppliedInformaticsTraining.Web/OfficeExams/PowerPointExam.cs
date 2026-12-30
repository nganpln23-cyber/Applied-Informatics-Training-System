using System.Xml.Linq;
using AppliedInformaticsTraining.Web.Models;
using static AppliedInformaticsTraining.Web.OfficeExams.PowerPointFile;
using static AppliedInformaticsTraining.Web.OfficeExams.OfficePackage;

namespace AppliedInformaticsTraining.Web.OfficeExams;

/// <summary>PowerPoint exam. Original tasks written from the public MO-310 skill list.</summary>
internal static class PowerPointExam
{
    private static OfficeTask T(int skill, string text, string howTo, Func<PowerPointFile, bool> check) => new(skill, text, howTo, f => check((PowerPointFile)f));

    private static bool Near(long a, long b) => Math.Abs(a - b) <= 25000; // 0.07 cm
    private static List<(long X, long Y, long W, long H)> Steps(PowerPointFile f) =>
        new[] { "Điền đơn", "Nộp phí", "Vào lớp" }.Select(t => Frame(f.SlideOf("Ba bước đăng ký").Shape(t))).OrderBy(b => b.X).ToList();
    private static XElement Chart(PowerPointFile f) => f.Linked(f.SlideOf("Doanh thu theo quý"), "chart").First();

    public static OfficeExam Create() => new("ppt-1", OfficeApp.PowerPoint, "MOS PowerPoint: Thi trên file Office", "MO-310",
        ["Quản lý bài trình chiếu", "Quản lý slide", "Chữ, hình và ảnh", "Bảng, biểu đồ, SmartArt", "Chuyển trang và hoạt hình"],
        [
            new("Giới thiệu trung tâm", "Bài giới thiệu cũ cần đổi khổ và dọn lại trước buổi tuyển sinh.", "ppt-1.pptx", "Giới thiệu trung tâm",
            [
                T(1, "Đổi khổ slide sang màn hình rộng 16:9.", "Design > Slide Size > Widescreen (16:9).",
                    f => { var s = f.Pres.Element(P + "sldSz")!; return Math.Abs((double)s.Attribute("cx")! / (double)s.Attribute("cy")! - 16.0 / 9) < 0.01; }),
                T(1, "Đổi phông của mọi tiêu đề slide sang Arial bằng cách sửa slide master.", "View > Slide Master, chọn hình trên cùng, chọn khung tiêu đề, đổi phông sang Arial.",
                    f => f.Parts("ppt/slideMasters/").Any(m => m.Descendants(P + "titleStyle").Concat(m.Descendants(P + "sp").Where(s => Holder(s) == "title"))
                        .Any(e => e.Descendants(A + "latin").Any(l => (string?)l.Attribute("typeface") == "Arial")))),
                T(1, "Đặt thuộc tính Title của bài là \"Giới thiệu 2026\".", "File > Info, gõ vào ô Title ở cột bên phải.",
                    f => f.Title == "Giới thiệu 2026"),
                T(2, "Hiện số slide trên mọi slide, trừ slide tiêu đề.", "Insert > Header & Footer, chọn Slide number và Don't show on title slide, Apply to All.",
                    f => { var n = f.Slides.Select(s => s.Shapes.Any(x => Holder(x) == "sldNum")).ToList(); return !n[0] && n.Skip(1).All(x => x); }),
                T(2, "Làm cho slide \"Kế hoạch nội bộ\" không hiện khi trình chiếu, vẫn giữ trong tệp.", "Chọn slide, Slide Show > Hide Slide.",
                    f => (string?)f.SlideOf("Kế hoạch nội bộ").Xml.Attribute("show") is "0" or "false"),
                T(2, "Tạo section tên \"Kết quả\" bắt đầu từ slide \"Kết quả đào tạo\".", "Chọn slide, Home > Section > Add Section, gõ tên.",
                    f => f.Pres.Descendants(P14 + "section").Any(s => Same((string?)s.Attribute("name"), "Kết quả") && (string?)s.Descendants(P14 + "sldId").FirstOrDefault()?.Attribute("id") == f.SlideOf("Kết quả đào tạo").Id)),
                T(2, "Đổi nền của riêng slide đầu tiên sang một màu khác trắng.", "Design > Format Background > Solid fill, chọn màu, không bấm Apply to All.",
                    f => f.Slides[0].Xml.Descendants(P + "bg").Any() && !f.Slides.Skip(1).Any(s => s.Xml.Descendants(P + "bg").Any())),
            ]),
            new("Hình và ảnh", "Các slide có hình đang đặt lệch và thiếu mô tả. Bạn chỉnh lại cho gọn.", "ppt-2.pptx", "Biểu tượng môn học",
            [
                T(3, "Cắt ảnh trên slide \"Giảng viên tiêu biểu\" theo hình bầu dục (Oval).", "Picture Format > Crop > Crop to Shape > Oval.",
                    f => f.SlideOf("Giảng viên tiêu biểu").Xml.Descendants(P + "pic").Any(p => (string?)p.Descendants(A + "prstGeom").FirstOrDefault()?.Attribute("prst") == "ellipse")),
                T(3, "Thêm mô tả \"Ảnh giảng viên của trung tâm\" cho ảnh đó để trình đọc màn hình đọc được.", "Picture Format > Alt Text.",
                    f => f.SlideOf("Giảng viên tiêu biểu").Xml.Descendants(P + "pic").Any(p => Same((string?)p.Descendants(P + "cNvPr").First().Attribute("descr"), "Ảnh giảng viên của trung tâm"))),
                T(3, "Trên slide \"Ba bước đăng ký\", canh ba hình thẳng nhau ở mép trên.", "Chọn cả ba hình, Shape Format > Align > Align Top.",
                    f => { var s = Steps(f); return s.All(b => Near(b.Y, s[0].Y)); }),
                T(3, "Cũng ba hình đó, chia khoảng cách theo chiều ngang cho đều.", "Chọn cả ba hình, Align > Distribute Horizontally.",
                    f => { var s = Steps(f); return Near(s[1].X - s[0].X - s[0].W, s[2].X - s[1].X - s[1].W); }),
                T(3, "Trên slide \"Biểu tượng môn học\", nhóm ba hình tròn thành một.", "Chọn cả ba hình, Ctrl + G.",
                    f => f.SlideOf("Biểu tượng môn học").Xml.Descendants(P + "grpSp").Any(g => g.Descendants(P + "sp").Select(Text).ToHashSet().IsSupersetOf(["Word", "Excel", "PowerPoint"]))),
                T(3, "Trên slide \"Phòng thực hành\", đưa hình ngôi sao Logo lên trên cùng.", "Mở Selection Pane, chọn Logo, Bring to Front.",
                    f => Text(f.SlideOf("Phòng thực hành").Xml.Descendants(P + "spTree").First().Elements().Last(e => e.Name == P + "sp" || e.Name == P + "pic" || e.Name == P + "grpSp")) == "Logo"),
                T(3, "Chia danh sách trên slide \"Quy định lớp học\" thành hai cột trong cùng khung.", "Home > Add or Remove Columns > Two Columns.",
                    f => (string?)f.SlideOf("Quy định lớp học").Body.Descendants(A + "bodyPr").First().Attribute("numCol") == "2"),
            ]),
            new("Số liệu năm", "Bài báo cáo số liệu cần sơ đồ, bảng và biểu đồ rõ hơn.", "ppt-3.pptx", "Số liệu năm 2026",
            [
                T(4, "Chuyển danh sách trên slide \"Quy trình học\" thành SmartArt, giữ đủ bốn bước.", "Đặt con trỏ trong danh sách, Home > Convert to SmartArt, chọn một mẫu.",
                    f => f.Linked(f.SlideOf("Quy trình học"), "diagramData").Select(Text).Any(t => new[] { "Đăng ký", "Học", "Kiểm tra", "Nhận kết quả" }.All(t.Contains))),
                T(4, "Thêm một hàng vào cuối bảng trên slide \"Số học viên\", ghi Tổng và 330.", "Đặt con trỏ ở ô cuối, nhấn Tab rồi gõ.",
                    f => { var r = f.SlideOf("Số học viên").Xml.Descendants(A + "tr").ToList(); return r.Count == 5 && r[4].Elements(A + "tc").Select(Text).SequenceEqual(["Tổng", "330"]); }),
                T(4, "Bật màu xen kẽ giữa các hàng của bảng đó.", "Table Design > Banded Rows.",
                    f => (string?)f.SlideOf("Số học viên").Xml.Descendants(A + "tblPr").First().Attribute("bandRow") is "1" or "true"),
                T(4, "Đổi biểu đồ trên slide \"Doanh thu theo quý\" từ dạng cột sang dạng đường (Line).", "Chart Design > Change Chart Type > Line.",
                    f => Chart(f).Descendants(C + "lineChart").Any() && !Chart(f).Descendants(C + "barChart").Any()),
                T(4, "Thêm tiêu đề \"Doanh thu 2026\" cho biểu đồ đó.", "Chart Design > Add Chart Element > Chart Title, gõ tên.",
                    f => ExcelFile.ChartTitle(Chart(f)) == "Doanh thu 2026"),
                T(3, "Trên slide \"Thông tin thêm\", gắn cho cụm \"trang web của trường\" liên kết tới https://example.edu.vn.", "Chọn cụm chữ, Ctrl + K, gõ địa chỉ vào ô Address.",
                    f =>
                    {
                        var s = f.SlideOf("Thông tin thêm");
                        var urls = f.Rels(s.Path).Where(r => r.Type == "hyperlink" && r.Target.TrimEnd('/').Equals("https://example.edu.vn", StringComparison.OrdinalIgnoreCase)).Select(r => r.Id).ToHashSet();
                        return Norm(string.Concat(s.Xml.Descendants(A + "r").Where(r => urls.Contains((string?)r.Descendants(A + "hlinkClick").FirstOrDefault()?.Attribute(R + "id") ?? "")).Select(r => r.Value))).Contains("trang web của trường");
                    }),
                T(3, "Đổi danh sách trên slide \"Các bước nộp hồ sơ\" thành danh sách đánh số.", "Chọn ba dòng, Home > Numbering.",
                    f => f.SlideOf("Các bước nộp hồ sơ").Body.Descendants(A + "p").Where(p => Norm(p.Value).Length > 0).All(p => p.Descendants(A + "buAutoNum").Any())),
            ]),
            new("Buổi giới thiệu", "Bài trình chiếu cho ngày hội cần hiệu ứng và tự chạy.", "ppt-4.pptx", "Buổi giới thiệu khoá học",
            [
                T(5, "Áp dụng hiệu ứng chuyển trang Push cho mọi slide.", "Transitions > Push, bấm Apply To All.",
                    f => f.Slides.All(s => s.Xml.Descendants(P + "transition").Any(t => t.Element(P + "push") != null))),
                T(5, "Đặt để mọi slide tự chuyển sau 10 giây.", "Transitions, chọn After và nhập 00:10, bấm Apply To All.",
                    f => f.Slides.All(s => s.Xml.Descendants(P + "transition").Any(t => (string?)t.Attribute("advTm") == "10000"))),
                T(5, "Trên slide \"Lời chào\", cho khung \"Xin chào\" xuất hiện bằng hiệu ứng Fade.", "Chọn khung, Animations > Fade ở nhóm Entrance.",
                    f => { var s = f.SlideOf("Lời chào"); return Effects(s, s.Shape("Xin chào")).Any(e => (string?)e.Attribute("presetClass") == "entr" && (string?)e.Attribute("presetID") == "10"); }),
                T(5, "Trên slide \"Hai ưu điểm\", cho hình \"Lớp ít người\" chạy cùng lúc với hình trước nó.", "Chọn hình, Animations > Start: With Previous.",
                    f => { var s = f.SlideOf("Hai ưu điểm"); return Effects(s, s.Shape("Lớp ít người")).Any(e => (string?)e.Attribute("nodeType") == "withEffect") && Effects(s, s.Shape("Học trên máy")).Count > 0; }),
                T(5, "Trên slide \"Nội dung buổi học\", cho danh sách xuất hiện lần lượt từng dòng, dùng hiệu ứng Entrance tuỳ ý.", "Chọn khung danh sách, chọn hiệu ứng, Effect Options > By Paragraph.",
                    f =>
                    {
                        var s = f.SlideOf("Nội dung buổi học");
                        return Effects(s, s.Body).Count(e => (string?)e.Attribute("presetClass") == "entr") >= 3 && s.Xml.Descendants(P + "bldP").Any(b => (string?)b.Attribute("spid") == ShapeId(s.Body) && (string?)b.Attribute("build") == "p");
                    }),
                T(3, "Trên slide \"Bước tiếp theo\", đổi hình chữ nhật \"Đăng ký\" thành mũi tên phải, giữ nguyên chữ.", "Shape Format > Edit Shape > Change Shape > Arrow: Right.",
                    f => (string?)f.SlideOf("Bước tiếp theo").Shape("Đăng ký").Descendants(A + "prstGeom").First().Attribute("prst") == "rightArrow"),
                T(1, "Tạo bài chiếu tuỳ chỉnh tên \"Bản ngắn\" gồm slide 1, 3 và 5.", "Slide Show > Custom Slide Show > Custom Shows > New, đặt tên, thêm ba slide.",
                    f => f.Pres.Descendants(P + "custShow").Any(c => Same((string?)c.Attribute("name"), "Bản ngắn")
                        && c.Descendants(P + "sld").Select(s => (string)s.Attribute(R + "id")!).SequenceEqual(new[] { 0, 2, 4 }.Select(i => f.Slides[i].RelId)))),
            ]),
            new("Kế hoạch tuần lễ tin học", "Bản kế hoạch đã góp ý xong, bạn sắp xếp lại và chuẩn bị trình chiếu.", "ppt-5.pptx", "Kế hoạch tuần lễ tin học",
            [
                T(1, "Xoá tất cả nhận xét trong bài.", "Review > Delete > Delete All Comments in This Presentation.",
                    f => f.Slides.Count > 0 && !f.Parts("ppt/comments/").Any(c => c.Elements().Any(e => e.Name.LocalName == "cm"))),
                T(2, "Chuyển slide \"Kết luận\" xuống cuối bài.", "Kéo slide trong khung bên trái, hoặc dùng Slide Sorter.",
                    f => f.Slides[^1].Title == "Kết luận"),
                T(2, "Tạo thêm một bản sao của slide \"Lịch hoạt động\", đặt ngay sau slide gốc.", "Chọn slide, Ctrl + D.",
                    f => { var t = f.Slides.Select(s => s.Title).ToList(); var i = t.IndexOf("Lịch hoạt động"); return t.Count(x => x == "Lịch hoạt động") == 2 && t[i + 1] == t[i] && Text(f.Slides[i].Xml) == Text(f.Slides[i + 1].Xml); }),
                T(2, "Đổi bố cục của slide \"So sánh hai phương án\" sang Two Content.", "Chọn slide, Home > Layout > Two Content.",
                    f => f.Linked(f.SlideOf("So sánh hai phương án"), "slideLayout").Any(l => (string?)l.Attribute("type") == "twoObj" || (string?)l.Element(P + "cSld")?.Attribute("name") == "Two Content")),
                T(1, "Đặt để bài chiếu lặp lại liên tục cho tới khi nhấn Esc.", "Slide Show > Set Up Slide Show, chọn Loop continuously until 'Esc'.",
                    f => (string?)f.Part("ppt/presProps.xml")?.Element(P + "showPr")?.Attribute("loop") is "1" or "true"),
                T(1, "Thêm ghi chú \"Chào khán giả\" cho slide đầu tiên.", "Bấm Notes ở thanh dưới, gõ ghi chú.",
                    f => f.Linked(f.Slides[0], "notesSlide").SelectMany(n => n.Descendants(P + "sp")).Any(s => Holder(s) == "body" && Text(s).TrimEnd('.') == "Chào khán giả")),
                T(1, "Đặt đầu trang \"Trung tâm Tin học\" cho trang phát (handout).", "View > Handout Master, gõ vào khung Header. Hoặc Insert > Header & Footer, thẻ Notes and Handouts.",
                    f => f.Parts("ppt/handoutMasters/").Any(h => h.Descendants(P + "sp").Any(s => Holder(s) == "hdr" && Text(s) == "Trung tâm Tin học"))),
            ]),
        ]);
}
