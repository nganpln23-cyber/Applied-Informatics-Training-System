using System.Xml.Linq;
using AppliedInformaticsTraining.Web.Models;
using static AppliedInformaticsTraining.Web.OfficeExams.ExcelFile;
using static AppliedInformaticsTraining.Web.OfficeExams.OfficePackage;

namespace AppliedInformaticsTraining.Web.OfficeExams;

/// <summary>Excel exam. Original tasks written from the public MO-210 skill list; works with Excel 2019 and Microsoft 365.</summary>
internal static class ExcelExam
{
    private static OfficeTask T(int skill, string text, string howTo, Func<ExcelFile, bool> check) => new(skill, text, howTo, f => check((ExcelFile)f));

    private static IEnumerable<int> Rows(int from, int to) => Enumerable.Range(from, to - from + 1);
    private static readonly string[] Provinces = ["Cần Thơ", "Đà Nẵng", "Hà Nội", "Huế"];

    private static XElement Table(ExcelFile f, string sheet) => f.Linked(sheet, "table").Single();
    private static XElement Chart(ExcelFile f) => f.Linked("ChiPhi", "drawing", "chart").First();
    private static double[] Scores(ExcelFile f, int row) => new[] { "B", "C", "D" }.Select(c => f["Diem", c + row].Number).OfType<double>().ToArray();

    public static OfficeExam Create() => new("excel-1", OfficeApp.Excel, "MOS Excel: Thi trên file Office", "MO-210",
        ["Trang tính và sổ tính", "Ô và vùng dữ liệu", "Bảng dữ liệu", "Công thức và hàm", "Biểu đồ"],
        [
            new("Đơn hàng", "Cửa hàng cần bảng đơn hàng có tính tiền, lọc và tổng cộng.", "excel-1.xlsx", "Mã đơn",
            [
                T(4, "Trên sheet DonHang, tính Thành tiền ở E2:E21 bằng Số lượng nhân Đơn giá.", "E2 gõ =C2*D2, bấm đúp fill handle để điền xuống.",
                    f => Rows(2, 21).All(r => f["DonHang", $"E{r}"] is { Formula: not null } e && e.Is(f["DonHang", $"C{r}"].Number!.Value * f["DonHang", $"D{r}"].Number!.Value))),
                T(3, "Chuyển vùng A1:E21 thành Table có tiêu đề, đặt tên bảng là BanHang.", "Ctrl + T, chọn My table has headers. Đổi tên ở Table Design > Table Name.",
                    f => (string?)Table(f, "DonHang").Attribute("displayName") == "BanHang" && ((string?)Table(f, "DonHang").Attribute("ref"))!.StartsWith("A1:E2")),
                T(3, "Sắp xếp dữ liệu theo Tỉnh từ A đến Z, mỗi đơn hàng vẫn giữ đúng thông tin của mình.", "Bấm mũi tên ở cột Tỉnh, chọn Sort A to Z.",
                    f =>
                    {
                        var rows = Rows(2, 21).Select(r => (Code: f["DonHang", $"A{r}"].Value, Rank: Array.IndexOf(Provinces, Norm(f["DonHang", $"B{r}"].Value)))).ToList();
                        // D02, D09, D10, D14 are the orders of Cần Thơ in the starter file.
                        return rows.All(x => x.Rank >= 0) && rows.Select(x => x.Rank).SequenceEqual(rows.Select(x => x.Rank).Order())
                               && rows.Where(x => x.Rank == 0).Select(x => x.Code).Order().SequenceEqual(["D02", "D09", "D10", "D14"]);
                    }),
                T(3, "Áp dụng kiểu Green, Table Style Medium 7 cho bảng.", "Table Design > Table Styles, nhóm Medium, chọn Medium 7.",
                    f => (string?)Table(f, "DonHang").Element(S + "tableStyleInfo")?.Attribute("name") == "TableStyleMedium7"),
                T(3, "Thêm hàng tổng của bảng, hiện tổng của cột Thành tiền.", "Table Design > Total Row, ở ô cuối cột Thành tiền chọn Sum.",
                    f => (int?)Table(f, "DonHang").Attribute("totalsRowCount") >= 1 && Table(f, "DonHang").Descendants(S + "tableColumn").Any(c => Same((string?)c.Attribute("name"), "Thành tiền") && (string?)c.Attribute("totalsRowFunction") == "sum")),
                T(2, "Dùng định dạng có điều kiện để tô nổi bật các ô Số lượng lớn hơn 50.", "Chọn C2:C21, Home > Conditional Formatting > Highlight Cells Rules > Greater Than, nhập 50.",
                    f => f.Sheet("DonHang").Elements(S + "conditionalFormatting").Any(c => ((string?)c.Attribute("sqref"))!.Split(' ').Any(a => a is "C2:C21" or "C:C" or "C1:C21" or "C2:C22")
                         && c.Elements(S + "cfRule").Any(r => (string?)r.Attribute("type") == "cellIs" && (string?)r.Attribute("operator") == "greaterThan" && r.Element(S + "formula")?.Value == "50" && r.Attribute("dxfId") != null))),
                T(1, "Giữ hàng tiêu đề luôn hiện khi cuộn xuống.", "View > Freeze Panes > Freeze Top Row.",
                    f => f.Sheet("DonHang").Descendants(S + "pane").Any(p => (string?)p.Attribute("state") is "frozen" or "frozenSplit" && (string?)p.Attribute("ySplit") == "1")),
            ]),
            new("Bảng điểm", "Giáo viên cần tính điểm trung bình và xếp kết quả cho 15 học viên.", "excel-2.xlsx", "Điểm trung bình cao nhất",
            [
                T(4, "Ở E2:E16, dùng hàm tính điểm trung bình ba môn của từng học viên. Môn chưa có điểm không tính.", "E2 gõ =AVERAGE(B2:D2), kéo xuống E16.",
                    f => Rows(2, 16).All(r => f["Diem", $"E{r}"].Uses("AVERAGE") && f["Diem", $"E{r}"].Is(Scores(f, r).Average()))),
                T(4, "Ở F2:F16, dùng hàm hiện \"Đạt\" nếu Trung bình từ 5 trở lên, ngược lại hiện \"Chưa đạt\".", "F2 gõ =IF(E2>=5,\"Đạt\",\"Chưa đạt\"), kéo xuống F16.",
                    f => Rows(2, 16).All(r => f["Diem", $"F{r}"].Uses("IF", "IFS") && Same(f["Diem", $"F{r}"].Value, Scores(f, r).Average() >= 5 ? "Đạt" : "Chưa đạt"))),
                T(4, "Ở I2, dùng hàm tìm điểm trung bình cao nhất trong cột E.", "=MAX(E2:E16)",
                    f => f["Diem", "I2"].Uses("MAX") && f["Diem", "I2"].Is(Rows(2, 16).Max(r => Scores(f, r).Average()))),
                T(4, "Ở I3, dùng hàm đếm số ô còn trống trong vùng điểm B2:D16.", "=COUNTBLANK(B2:D16)",
                    f => f["Diem", "I3"].Uses("COUNTBLANK") && f["Diem", "I3"].Is(Rows(2, 16).Sum(r => 3 - Scores(f, r).Length))),
                T(2, "Hiển thị E2:E16 với đúng một chữ số thập phân.", "Ctrl + 1 > Number, Decimal places là 1.",
                    f => Rows(2, 16).All(r => f.NumberFormat(f["Diem", $"E{r}"].Style)?.Split(';')[0].TrimEnd('_', ' ', ')') is "0.0" or "#,##0.0")),
                T(2, "Thêm thanh dữ liệu (data bar) cho điểm Excel ở C2:C16.", "Chọn C2:C16, Home > Conditional Formatting > Data Bars.",
                    f => f.Sheet("Diem").Elements(S + "conditionalFormatting").Any(c => (string?)c.Attribute("sqref") == "C2:C16" && c.Descendants(S + "dataBar").Any())),
                T(2, "Đặt tên DiemTB cho vùng E2:E16.", "Chọn vùng, gõ DiemTB vào Name Box, nhấn Enter.",
                    f => f.Name("DiemTB") == "Diem!E2:E16"),
            ]),
            new("Danh sách nhân viên", "Phòng nhân sự cần tách mã phòng và chuẩn hoá họ tên.", "excel-3.xlsx", "Danh sách nhân viên",
            [
                T(4, "Mã nhân viên có dạng NV-KT-001. Ở D4:D18, dùng hàm lấy hai chữ cái ở giữa (ví dụ KT).", "D4 gõ =MID(A4,4,2), kéo xuống D18.",
                    f => Rows(4, 18).All(r => f["NhanVien", $"D{r}"].Uses("MID") && f["NhanVien", $"D{r}"].Value == f["NhanVien", $"A{r}"].Value.Substring(3, 2))),
                T(4, "Ở E4:E18, dùng hàm ghép Họ và Tên, cách nhau một dấu cách.", "E4 gõ =CONCAT(B4,\" \",C4) hoặc =TEXTJOIN(\" \",TRUE,B4:C4), kéo xuống.",
                    f => Rows(4, 18).All(r => f["NhanVien", $"E{r}"].Uses("CONCAT", "CONCATENATE", "TEXTJOIN") && f["NhanVien", $"E{r}"].Value == f["NhanVien", $"B{r}"].Value + " " + f["NhanVien", $"C{r}"].Value)),
                T(4, "Ở F4:F18, dùng hàm viết hoa toàn bộ Tên.", "F4 gõ =UPPER(C4), kéo xuống F18.",
                    f => Rows(4, 18).All(r => f["NhanVien", $"F{r}"].Uses("UPPER") && f["NhanVien", $"F{r}"].Value == f["NhanVien", $"C{r}"].Value.ToUpperInvariant())),
                T(4, "Ở I4, dùng hàm đếm số nhân viên theo cột Tên (C4:C18).", "=COUNTA(C4:C18). COUNT chỉ đếm số nên cho kết quả 0.",
                    f => f["NhanVien", "I4"].Uses("COUNTA") && f["NhanVien", "I4"].Is(15)),
                T(2, "Gộp A1:G1 thành một ô và canh giữa tiêu đề.", "Chọn A1:G1, Home > Merge & Center.",
                    f => f.Sheet("NhanVien").Descendants(S + "mergeCell").Any(m => (string?)m.Attribute("ref") == "A1:G1") && (string?)f.Format(f["NhanVien", "A1"].Style)?.Element(S + "alignment")?.Attribute("horizontal") == "center"),
                T(2, "Cho nội dung ghi chú ở G4 tự xuống dòng trong ô.", "Chọn G4, Home > Wrap Text.",
                    f => (string?)f.Format(f["NhanVien", "G4"].Style)?.Element(S + "alignment")?.Attribute("wrapText") is "1" or "true"),
                T(1, "Gắn cho ô A21 liên kết tới https://example.edu.vn, giữ nguyên chữ đang có.", "Chọn A21, Ctrl + K, gõ địa chỉ vào ô Address.",
                    f =>
                    {
                        var id = (string?)f.Sheet("NhanVien").Descendants(S + "hyperlink").FirstOrDefault(h => (string?)h.Attribute("ref") == "A21")?.Attribute(R + "id");
                        return id != null && f.Rels(f.SheetPath("NhanVien")).First(r => r.Id == id).Target.TrimEnd('/').Equals("https://example.edu.vn", StringComparison.OrdinalIgnoreCase)
                               && Same(f["NhanVien", "A21"].Value, "Trang web trung tâm");
                    }),
            ]),
            new("Chi phí sáu tháng", "Báo cáo chi phí cần biểu đồ để trình bày trong cuộc họp.", "excel-4.xlsx", "Tháng 6",
            [
                T(5, "Trên sheet ChiPhi, tạo biểu đồ cột (Clustered Column) từ A1:C7, gồm Điện và Nước theo tháng.", "Chọn A1:C7, Insert > Column > Clustered Column.",
                    f => Chart(f).Descendants(C + "barChart").Any(b => (string?)b.Element(C + "barDir")?.Attribute("val") == "col" && (string?)b.Element(C + "grouping")?.Attribute("val") is null or "clustered" && b.Elements(C + "ser").Count() == 2)),
                T(5, "Đặt tên biểu đồ vừa tạo là \"Chi phí điện nước\".", "Bấm vào Chart Title và gõ tên.",
                    f => ChartTitle(Chart(f)) == "Chi phí điện nước"),
                T(5, "Đưa chú giải của biểu đồ sang bên phải.", "Chart Design > Add Chart Element > Legend > Right.",
                    f => Chart(f).Descendants(C + "legend").Any(l => (string?)l.Element(C + "legendPos")?.Attribute("val") is null or "r")),
                T(5, "Thêm mô tả \"Biểu đồ chi phí điện nước theo tháng\" cho trình đọc màn hình vào biểu đồ.", "Chọn biểu đồ, Format > Alt Text.",
                    f => f.Linked("ChiPhi", "drawing").SelectMany(d => d.Descendants(Xdr + "graphicFrame")).Any(g => Same((string?)g.Descendants(Xdr + "cNvPr").First().Attribute("descr"), "Biểu đồ chi phí điện nước theo tháng"))),
                T(5, "Chuyển biểu đồ trên sheet NamTruoc sang một chart sheet riêng.", "Chọn biểu đồ, Chart Design > Move Chart > New sheet.",
                    f => f.Parts("xl/chartsheets/").Any() && f.Linked("NamTruoc", "drawing", "chart").Count == 0),
                T(2, "Ở E2:E7 của sheet ChiPhi, chèn sparkline dạng Column cho dữ liệu B2:D7 của từng tháng.", "Chọn E2:E7, Insert > Sparklines > Column, Data Range B2:D7.",
                    f =>
                    {
                        var g = f.Sheet("ChiPhi").Descendants().Where(e => e.Name.LocalName == "sparklineGroup" && (string?)e.Attribute("type") == "column").ToList();
                        return g.Descendants().Where(e => e.Name.LocalName == "sqref").Select(e => e.Value).ToHashSet().IsSupersetOf(Rows(2, 7).Select(r => $"E{r}"));
                    }),
                T(1, "Đặt để mọi cột của sheet ChiPhi in vừa trên một trang theo chiều ngang.", "Page Layout > Scale to Fit, Width chọn 1 page.",
                    f => (string?)f.Sheet("ChiPhi").Element(S + "sheetPr")?.Element(S + "pageSetUpPr")?.Attribute("fitToPage") is "1" or "true" && ((int?)f.Sheet("ChiPhi").Element(S + "pageSetup")?.Attribute("fitToWidth") ?? 1) == 1),
            ]),
            new("Kho hàng", "Danh sách kho dài nhiều trang, cần chuẩn bị để in và dọn lại định dạng.", "excel-5.xlsx", "Tồn cuối",
            [
                T(1, "Cho hàng 1 của sheet Kho xuất hiện ở đầu mỗi trang in.", "Page Layout > Print Titles, Rows to repeat at top là $1:$1.",
                    f => f.Name("_xlnm.Print_Titles", "Kho")?.Split(',').Contains("Kho!1:1") == true),
                T(1, "Đặt để sheet Kho chỉ in vùng A1:F40.", "Chọn A1:F40, Page Layout > Print Area > Set Print Area.",
                    f => f.Name("_xlnm.Print_Area", "Kho") == "Kho!A1:F40"),
                T(1, "Thêm số trang vào giữa chân trang của sheet Kho.", "Insert > Header & Footer, sang ô giữa của chân trang, bấm Page Number.",
                    f => (f.Sheet("Kho").Element(S + "headerFooter")?.Element(S + "oddFooter")?.Value ?? "").Split("&C") is { Length: 2 } x && x[1].Split("&R")[0].Contains("&P")),
                T(1, "Đặt độ rộng cột B của sheet Kho là 25.", "Chuột phải tiêu đề cột B, Column Width, nhập 25.",
                    f => f.Sheet("Kho").Descendants(S + "col").Any(c => (int)c.Attribute("min")! <= 2 && (int)c.Attribute("max")! >= 2 && Math.Abs((double)c.Attribute("width")! - 25.4) <= 0.5)),
                T(2, "Chép H2:H5 (đang nằm dọc) sang J2 theo chiều ngang, thành J2:M2.", "Copy H2:H5, chọn J2, Paste Special > Transpose.",
                    f => new[] { "J2", "K2", "L2", "M2" }.Select(a => Norm(f["Kho", a].Value)).SequenceEqual(["Quận 1", "Quận 3", "Thủ Đức", "Bình Thạnh"])),
                T(2, "Xoá mọi định dạng có điều kiện trên sheet Kho.", "Home > Conditional Formatting > Clear Rules > Clear Rules from Entire Sheet.",
                    f => !f.Sheet("Kho").Descendants().Any(e => e.Name.LocalName == "conditionalFormatting") && f["Kho", "F2"].Number != null),
                T(3, "Trên sheet NhaCungCap, đổi bảng thành vùng dữ liệu thường, giữ nguyên dữ liệu.", "Table Design > Convert to Range.",
                    f => f.Linked("NhaCungCap", "table").Count == 0 && f["NhaCungCap", "A4"].Value == "N3"),
            ]),
        ]);
}
