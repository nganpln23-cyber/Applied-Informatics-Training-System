using System.Xml.Linq;
using AppliedInformaticsTraining.Web.Models;
using static AppliedInformaticsTraining.Web.OfficeExams.WordFile;
using static AppliedInformaticsTraining.Web.OfficeExams.OfficePackage;

namespace AppliedInformaticsTraining.Web.OfficeExams;

/// <summary>Word exam. Original tasks written from the public MO-110 skill list.</summary>
internal static class WordExam
{
    private static OfficeTask T(int skill, string text, string howTo, Func<WordFile, bool> check) => new(skill, text, howTo, f => check((WordFile)f));

    private const int Cm = 567; // twips
    private const long EmuCm = 360000;

    public static OfficeExam Create() => new("word-1", OfficeApp.Word, "MOS Word: Thi trên file Office", "MO-110",
        ["Quản lý tài liệu", "Văn bản, đoạn và section", "Bảng và danh sách", "Tham chiếu", "Hình ảnh và đồ hoạ", "Cộng tác"],
        [
            new("Thông báo khai giảng", "Trung tâm cần gửi thông báo mở khoá mới. Bạn hoàn thiện tài liệu trước khi in.", "word-1.docx", "nộp hồ sơ tại văn phòng trung tâm",
            [
                T(1, "Đặt lề trái và lề phải của trang là 2 cm.", "Layout > Margins > Custom Margins, nhập Left và Right là 2 cm.",
                    f => f.Sections.All(s => Near(Int(s.Element(W + "pgMar"), "left"), 2 * Cm, 8) && Near(Int(s.Element(W + "pgMar"), "right"), 2 * Cm, 8))),
                T(1, "Thêm chữ mờ \"BẢN NHÁP\" nằm sau văn bản trên mọi trang.", "Design > Watermark > Custom Watermark > Text watermark, gõ BẢN NHÁP.",
                    f => f.Parts("word/header").Any(h => h.Descendants().Any(e => e.Name.LocalName == "textpath" && Same((string?)e.Attribute("string"), "BẢN NHÁP")))),
                T(2, "Áp dụng kiểu có sẵn Title cho dòng đầu tiên của tài liệu.", "Đặt con trỏ ở dòng đầu, Home > Styles > Title.",
                    f => f.Style(f.Para("Thông báo khai giảng")) == "title"),
                T(2, "Đổi mọi chữ \"học sinh\" thành \"học viên\" trong cả tài liệu.", "Ctrl + H, gõ hai cụm chữ rồi bấm Replace All.",
                    f => { var t = Text(f.Body).ToLowerInvariant(); return !t.Contains("học sinh") && t.Split("học viên").Length - 1 >= 3; }),
                T(2, "Ở đoạn bắt đầu bằng \"Trung tâm Tin học mở khoá mới\", đặt giãn dòng 1,5 và khoảng cách sau đoạn 12 pt.", "Mở hộp thoại Paragraph: Line spacing 1.5 lines, After 12 pt.",
                    f => Prop(f.Para("Trung tâm Tin học mở khoá mới"), "spacing") is { } s && Int(s, "line") == 360 && ((string?)s.Attribute(W + "lineRule") ?? "auto") == "auto" && Int(s, "after") == 240),
                T(3, "Ba giấy tờ dưới dòng \"Hồ sơ gồm\" đang dùng dấu chấm đầu dòng. Đổi thành danh sách đánh số 1, 2, 3.", "Chọn ba dòng, Home > Numbering.",
                    f => new[] { "Đơn đăng ký", "Bản sao giấy tờ", "Hai ảnh" }.All(t => f.List(f.Para(t)).Format == "decimal")),
                T(5, "Thêm mô tả \"Phòng máy của trung tâm\" cho ảnh để trình đọc màn hình đọc được.", "Chọn ảnh, Picture Format > Alt Text.",
                    f => f.Body.Descendants(Wp + "docPr").Any(d => Same((string?)d.Attribute("descr"), "Phòng máy của trung tâm"))),
            ]),
            new("Báo cáo tổng kết", "Báo cáo cuối năm cần có mục lục, số trang và chú thích nguồn số liệu.", "word-2.docx", "18 lớp với 412 học viên",
            [
                T(4, "Ngay dưới dòng \"Mục lục\", chèn mục lục tự động lấy từ các tiêu đề.", "References > Table of Contents, chọn một mẫu Automatic Table.",
                    f => f.HasField(f.Body, "TOC")),
                T(1, "Thêm số trang ở cuối mọi trang.", "Insert > Page Number > Bottom of Page.",
                    f => f.Parts("word/footer").Any(x => f.HasField(x, "PAGE"))),
                T(2, "Bắt đầu phần \"Phụ lục\" ở trang mới, thuộc một section mới.", "Đặt con trỏ trước chữ Phụ lục, Layout > Breaks > Next Page.",
                    f =>
                    {
                        var ps = f.Paras;
                        var i = ps.FindIndex(p => Text(p) == "Phụ lục" && f.Style(p) == "heading 1");
                        // The type of a break is stored in the section that starts after it.
                        var type = Val(f.Sections.First(s => s.Parent == f.Body || ps.IndexOf(s.Ancestors(W + "p").First()) >= i).Element(W + "type")) ?? "nextPage";
                        // The break sits in the paragraph before, or in an empty one just above it.
                        return i > 0 && type == "nextPage" && ps.Take(i).Reverse().TakeWhile((p, n) => n == 0 || Text(ps[i - n]).Length == 0).Any(p => Prop(p, "sectPr") != null);
                    }),
                T(4, "Sau cụm \"tỉ lệ hoàn thành khoá học đạt 91%\", chèn chú thích cuối trang có nội dung \"Số liệu tính đến tháng 12\".", "Đặt con trỏ sau 91%, References > Insert Footnote, gõ nội dung.",
                    f => f.Para("tỉ lệ hoàn thành").Descendants(W + "footnoteReference").Any() && f.Part("word/footnotes.xml")!.Elements(W + "footnote").Any(n => Text(n).TrimEnd('.') == "Số liệu tính đến tháng 12")),
                T(2, "Áp dụng kiểu Heading 1 cho dòng \"Kết luận\".", "Đặt con trỏ ở dòng Kết luận, Home > Styles > Heading 1.",
                    f => f.Paras.Any(p => Text(p) == "Kết luận" && f.Style(p) == "heading 1")),
                T(1, "Đặt thuộc tính Title của tài liệu là \"Báo cáo tổng kết 2026\".", "File > Info, gõ vào ô Title ở cột bên phải.",
                    f => f.Title == "Báo cáo tổng kết 2026"),
                T(2, "Chia đoạn văn dưới tiêu đề \"Bản tin nội bộ\" thành hai cột.", "Chọn đoạn văn, Layout > Columns > Two.",
                    f =>
                    {
                        var p = f.Para("Phòng máy số 2 được thay mới");
                        var ps = f.Paras;
                        var s = ps.Skip(ps.IndexOf(p)).Select(x => Prop(x, "sectPr")).FirstOrDefault(x => x != null) ?? f.Body.Element(W + "sectPr");
                        return Int(s?.Element(W + "cols"), "num") == 2;
                    }),
            ]),
            new("Kết quả kiểm tra", "Bảng điểm và quy định phòng thi cần trình bày lại cho dễ đọc.", "word-3.docx", "Tổng hợp theo phòng",
            [
                T(3, "Làm cho hàng tiêu đề của bảng điểm lớp K12 tự xuất hiện ở đầu mỗi trang.", "Đặt con trỏ ở hàng đầu, Table Layout > Repeat Header Rows.",
                    f => On(Rows(f.Table("Lê Minh"))[0].Element(W + "trPr")?.Element(W + "tblHeader"), W + "val")),
                T(3, "Sắp xếp bảng điểm lớp K12 theo cột Điểm, từ cao xuống thấp.", "Table Layout > Sort, Sort by Điểm, Type Number, Descending, chọn Header row.",
                    f =>
                    {
                        var rows = Rows(f.Table("Lê Minh")).Select(Row).ToList();
                        var d = rows.Skip(1).Select(r => decimal.Parse(r[2].Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture)).ToList();
                        return rows[0][1] == "Họ tên" && d.Count == 30 && d.SequenceEqual(d.OrderByDescending(x => x));
                    }),
                T(3, "Đặt lề trái và lề phải bên trong các ô của bảng điểm lớp K12 là 0,3 cm.", "Table Layout > Cell Margins, Left và Right là 0,3 cm.",
                    f =>
                    {
                        var m = f.Table("Lê Minh").Element(W + "tblPr")?.Element(W + "tblCellMar");
                        return Near(Int(m?.Element(W + "left") ?? m?.Element(W + "start"), "w"), 170, 5) && Near(Int(m?.Element(W + "right") ?? m?.Element(W + "end"), "w"), 170, 5);
                    }),
                T(3, "Trong bảng \"Tổng hợp theo phòng\", gộp ba ô đầu của hàng cuối (hàng Tổng) thành một ô.", "Chọn ba ô, Table Layout > Merge Cells.",
                    f => { var r = Rows(f.Table("Giám thị"))[^1]; return r.Elements(W + "tc").Count() == 2 && Int(r.Elements(W + "tc").First().Element(W + "tcPr")?.Element(W + "gridSpan"), "val") == 3; }),
                T(3, "Áp dụng kiểu Grid Table 4 - Accent 1 cho bảng \"Tổng hợp theo phòng\".", "Table Design > Table Styles, nhóm Grid Tables, chọn Grid Table 4 - Accent 1.",
                    f => f.Style(f.Table("Giám thị")).Replace(" ", "").Replace("-", "") == "gridtable4accent1"),
                T(3, "Chuyển ba dòng chữ dưới \"Danh sách thi lại\" thành bảng 4 cột, dữ liệu đang ngăn cách bằng dấu tab.", "Chọn ba dòng, Insert > Table > Convert Text to Table, chọn Tabs.",
                    f => { var r = Rows(f.Table("Trần Bảo")); return r.Count == 3 && r.All(x => Row(x).Count == 4) && Row(r[1]).SequenceEqual(["Lê Thu", "Word", "05/01", "A203"]); }),
                T(3, "Danh sách dưới \"Cách nộp bài\" đang bắt đầu bằng số 4. Hãy cho danh sách này bắt đầu lại từ 1.", "Bấm chuột phải vào số 4, chọn Restart at 1.",
                    f =>
                    {
                        var (first, second) = (f.List(f.Para("Tắt điện thoại")), f.List(f.Para("Lưu tệp vào ổ D")));
                        return second.Format == "decimal" && second.NumId != first.NumId && f.List(f.Para("Báo giám thị")).NumId == second.NumId;
                    }),
            ]),
            new("Tờ rơi ngày hội", "Tờ rơi giới thiệu ngày hội tin học cần thêm hình và trang trí.", "word-4.docx", "chia thành bốn khu vực",
            [
                T(5, "Cho văn bản chạy quanh khung vuông của logo (kiểu Square).", "Chọn logo, Picture Format > Wrap Text > Square.",
                    f => f.Body.Descendants(Wp + "anchor").Any(a => a.Descendants(A + "blip").Any() && a.Element(Wp + "wrapSquare") != null)),
                T(5, "Đổi chiều rộng logo thành 4 cm, giữ nguyên tỉ lệ ảnh.", "Chọn logo, Picture Format, nhập Width là 4 cm.",
                    f => f.Body.Descendants(Wp + "extent").Where(e => e.Parent!.Descendants(A + "blip").Any()).Any(e =>
                        Math.Abs((long)e.Attribute("cx")! - 4 * EmuCm) < EmuCm / 20 && Math.Abs((double)(long)e.Attribute("cx")! / (long)e.Attribute("cy")! - 4.0 / 3) < 0.03)),
                T(5, "Dưới dòng \"Các bước tham gia\", chèn SmartArt có ba ô lần lượt là Đăng ký, Làm bài, Nhận quà.", "Insert > SmartArt > Process, chọn Basic Process, gõ ba dòng trong Text Pane.",
                    f => f.Parts("word/diagrams/data").Select(d => string.Join('|', d.Descendants(A + "p").Select(p => Norm(string.Concat(p.Descendants(A + "t").Select(t => t.Value)))).Where(t => t.Length > 0)))
                        .Contains("Đăng ký|Làm bài|Nhận quà")),
                T(5, "Chèn một hộp văn bản có chữ \"Vào cửa tự do\".", "Insert > Text Box > Draw Text Box, gõ chữ.",
                    f => f.Body.Descendants(W + "txbxContent").Any(t => Text(t) == "Vào cửa tự do")),
                T(1, "Thêm viền kiểu Box quanh trang.", "Design > Page Borders, chọn Box, OK.",
                    f => f.Sections.All(s => new[] { "top", "left", "bottom", "right" }.All(x => Val(s.Element(W + "pgBorders")?.Element(W + x)) is { } v and not ("nil" or "none")))),
                T(1, "Đặt màu nền trang, chọn một màu nhạt tuỳ ý.", "Design > Page Color.",
                    f => (string?)f.Doc.Element(W + "background")?.Attribute(W + "color") is { } c && c.ToUpperInvariant() is not ("FFFFFF" or "AUTO")),
                T(1, "Gắn cho cụm \"trang web của trường\" liên kết tới https://example.edu.vn.", "Chọn cụm chữ, Ctrl + K, gõ địa chỉ vào ô Address.",
                    f =>
                    {
                        var urls = f.Rels("word/document.xml").Where(r => r.Type == "hyperlink" && r.Target.TrimEnd('/').Equals("https://example.edu.vn", StringComparison.OrdinalIgnoreCase)).Select(r => r.Id).ToHashSet();
                        return f.Body.Descendants(W + "hyperlink").Any(h => urls.Contains((string?)h.Attribute(R + "id") ?? "") && Text(h).Contains("trang web của trường"));
                    }),
            ]),
            new("Hợp đồng đào tạo", "Hợp đồng đã được hai đồng nghiệp góp ý. Bạn xử lý góp ý và hoàn thiện bản cuối.", "word-5.docx", "thoả thuận các điều khoản sau",
            [
                T(6, "Nhận tất cả thay đổi đang được theo dõi trong tài liệu.", "Review > Accept > Accept All Changes.",
                    f => !f.Body.Descendants().Any(e => e.Name == W + "ins" || e.Name == W + "del" || e.Name == W + "moveFrom" || e.Name == W + "moveTo")
                         && Text(f.Para("Khoá học kéo dài")).StartsWith("Khoá học kéo dài ba tháng") && Text(f.Para("Học phí nộp")).Contains("trước buổi học đầu tiên")),
                T(6, "Đánh dấu nhận xét của Lan là đã xử lý, không xoá nhận xét đó.", "Mở menu ba chấm của nhận xét, chọn Resolve thread.",
                    f => f.CommentsBy("Lan") is { Count: > 0 } c && c.All(done => done)),
                T(6, "Xoá nhận xét của Minh.", "Chọn nhận xét của Minh, Review > Delete.",
                    f => f.Has("word/document.xml") && f.CommentsBy("Minh").Count == 0),
                T(2, "Áp dụng kiểu Heading 2 cho dòng \"Điều 3. Trách nhiệm của học viên\", giống Điều 1 và Điều 2.", "Đặt con trỏ ở dòng đó, Home > Styles > Heading 2.",
                    f => f.Style(f.Para("Điều 3.")) == "heading 2"),
                T(2, "Xoá mọi định dạng của dòng bắt đầu bằng \"Ghi chú\", giữ nguyên chữ.", "Chọn cả dòng, Home > Clear All Formatting.",
                    f => { var p = f.Para("Ghi chú: hợp đồng"); return !p.Elements(W + "r").Select(r => r.Element(W + "rPr")).Any(r => r?.Elements().Any(e => e.Name != W + "lang") == true); }),
                T(2, "Ở đoạn bắt đầu bằng \"Căn cứ Quy chế\", giữ dòng đầu sát lề và thụt các dòng còn lại vào 1 cm.", "Mở hộp thoại Paragraph, Special chọn Hanging, By 1 cm.",
                    f => Near(Int(Prop(f.Para("Căn cứ Quy chế"), "ind"), "hanging"), Cm, 6)),
                T(2, "Chèn ký hiệu © ngay trước chữ \"Trung tâm Tin học\" ở dòng dưới tên hợp đồng.", "Đặt con trỏ trước chữ Trung tâm, Insert > Symbol, chọn ©.",
                    f => Text(f.Para("thoả thuận các điều khoản")).Replace(" ", "").StartsWith("©TrungtâmTinhọc")),
            ]),
        ]);
}
