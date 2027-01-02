using System.Globalization;
using System.Xml.Linq;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using static AppliedInformaticsTraining.Web.OfficeExams.OfficePackage;

namespace AppliedInformaticsTraining.Web.OfficeExams;

public enum RuleParam { None, Count, Text, Number, Font, Align, Margins }

public record RuleInfo(string Key, OfficeApp App, string Label, RuleParam Param, string Example);

/// <summary>
/// Rules an instructor can attach to a grading criterion (A03). Each one opens the submitted .docx / .pptx / .xlsx on the server
/// and reports pass or fail with what was found. Cells and formulas of Excel are checked by <see cref="ExcelChecker"/>.
/// </summary>
public static class OfficeRules
{
    public static readonly IReadOnlyList<RuleInfo> All =
    [
        new("WordFont", OfficeApp.Word, "Phông chữ (và cỡ chữ) của nội dung", RuleParam.Font, "Times New Roman; 13"),
        new("WordAlign", OfficeApp.Word, "Căn lề các đoạn văn", RuleParam.Align, "đều"),
        new("WordLineSpacing", OfficeApp.Word, "Giãn dòng các đoạn văn", RuleParam.Number, "1.5"),
        new("WordMargins", OfficeApp.Word, "Lề trang (cm)", RuleParam.Margins, "trên=2; dưới=2; trái=3; phải=1.5"),
        new("WordLandscape", OfficeApp.Word, "Có trang giấy ngang", RuleParam.None, ""),
        new("WordColumns", OfficeApp.Word, "Có phần chia cột (số cột)", RuleParam.Count, "2"),
        new("WordHeadings", OfficeApp.Word, "Số tiêu đề dùng style Heading", RuleParam.Count, "3"),
        new("WordList", OfficeApp.Word, "Số dòng trong danh sách (bullet / đánh số)", RuleParam.Count, "5"),
        new("WordTables", OfficeApp.Word, "Số bảng", RuleParam.Count, "1"),
        new("WordImages", OfficeApp.Word, "Số hình ảnh", RuleParam.Count, "1"),
        new("WordToc", OfficeApp.Word, "Có mục lục tự động", RuleParam.None, ""),
        new("WordPageNumber", OfficeApp.Word, "Có số trang ở đầu / chân trang", RuleParam.None, ""),
        new("WordHeader", OfficeApp.Word, "Đầu / chân trang có chữ", RuleParam.Text, "Trung tâm Tin học"),
        new("WordFootnotes", OfficeApp.Word, "Số chú thích chân trang", RuleParam.Count, "3"),
        new("WordText", OfficeApp.Word, "Văn bản có chữ", RuleParam.Text, "Kết luận"),

        new("PptSlides", OfficeApp.PowerPoint, "Số slide", RuleParam.Count, "5"),
        new("PptTitles", OfficeApp.PowerPoint, "Mọi slide đều có tiêu đề", RuleParam.None, ""),
        new("PptText", OfficeApp.PowerPoint, "Bài có chữ", RuleParam.Text, "Cảm ơn"),
        new("PptTables", OfficeApp.PowerPoint, "Số bảng", RuleParam.Count, "1"),
        new("PptCharts", OfficeApp.PowerPoint, "Số biểu đồ", RuleParam.Count, "1"),
        new("PptImages", OfficeApp.PowerPoint, "Số hình ảnh", RuleParam.Count, "3"),
        new("PptSmartArt", OfficeApp.PowerPoint, "Số SmartArt", RuleParam.Count, "1"),
        new("PptTransitions", OfficeApp.PowerPoint, "Mọi slide có hiệu ứng chuyển slide", RuleParam.None, ""),
        new("PptAnimations", OfficeApp.PowerPoint, "Số slide có hiệu ứng đối tượng", RuleParam.Count, "1"),
        new("PptNotes", OfficeApp.PowerPoint, "Số slide có ghi chú người trình bày", RuleParam.Count, "5"),
        new("PptSlideNumber", OfficeApp.PowerPoint, "Số slide có hiện số trang", RuleParam.Count, "4"),
        new("PptLinks", OfficeApp.PowerPoint, "Số liên kết", RuleParam.Count, "3"),
        new("PptSections", OfficeApp.PowerPoint, "Số section", RuleParam.Count, "3"),

        new("XlFunction", OfficeApp.Excel, "Có công thức dùng hàm", RuleParam.Text, "VLOOKUP"),
        new("XlCharts", OfficeApp.Excel, "Số biểu đồ", RuleParam.Count, "1"),
        new("XlPivots", OfficeApp.Excel, "Số PivotTable", RuleParam.Count, "1"),
        new("XlTables", OfficeApp.Excel, "Số bảng (Format as Table)", RuleParam.Count, "1"),
        new("XlCondFormat", OfficeApp.Excel, "Có định dạng có điều kiện", RuleParam.None, ""),
        new("XlValidation", OfficeApp.Excel, "Có kiểm tra dữ liệu nhập", RuleParam.None, ""),
        new("XlFreeze", OfficeApp.Excel, "Có cố định dòng / cột", RuleParam.None, ""),
    ];

    private static RuleInfo? Find(string? key) => All.FirstOrDefault(r => r.Key == key);

    private static readonly Dictionary<string, string[]> Aligns = new()
    {
        ["đều"] = ["both", "distribute"], ["giữa"] = ["center"], ["trái"] = ["left", "start"], ["phải"] = ["right", "end"]
    };
    private static readonly Dictionary<string, string> MarginNames = new() { ["trên"] = "top", ["dưới"] = "bottom", ["trái"] = "left", ["phải"] = "right" };

    private static double? Num(string? s) =>
        double.TryParse(s?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : null;

    private static Dictionary<string, double>? Margins(string? s)
    {
        var map = new Dictionary<string, double>();
        foreach (var part in (s ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=');
            if (kv.Length != 2 || !MarginNames.TryGetValue(Norm(kv[0]).ToLowerInvariant(), out var side) || Num(kv[1]) is not { } cm) return null;
            map[side] = cm;
        }
        return map.Count == 0 ? null : map;
    }

    private static (string Name, double? Size) Font(string? s)
    {
        var parts = (s ?? "").Split(';');
        return (Norm(parts[0]), parts.Length > 1 ? Num(parts[1]) : null);
    }

    /// <summary>Error message of a rule as typed by the instructor, or null.</summary>
    public static string? Validate(string key, string? param, OfficeApp app)
    {
        if (Find(key) is not { } rule) return "cách tự kiểm tra không tồn tại.";
        if (rule.App != app) return $"\"{rule.Label}\" chỉ dùng cho bài {rule.App.ToDisplay()}.";
        var ok = rule.Param switch
        {
            RuleParam.None => true,
            RuleParam.Count => int.TryParse(param, out var n) && n is > 0 and <= 500,
            RuleParam.Number => Num(param) != null,
            RuleParam.Font => Font(param).Name.Length > 0 && (param!.Split(';').Length == 1 || param.Split(';').Length == 2 && Font(param).Size != null),
            RuleParam.Align => Aligns.ContainsKey(Norm(param).ToLowerInvariant()),
            RuleParam.Margins => Margins(param) != null,
            _ => !string.IsNullOrWhiteSpace(param)
        };
        return ok ? null : $"\"{rule.Label}\" cần giá trị dạng: {rule.Example}";
    }

    public static (IReadOnlyList<AutoCheckResult> Results, string? Error) Check(string? path, OfficeApp app, IReadOnlyList<GradingChecklist> items)
    {
        var ext = app switch { OfficeApp.Word => ".docx", OfficeApp.Excel => ".xlsx", _ => ".pptx" };
        if (path?.EndsWith(ext, StringComparison.OrdinalIgnoreCase) != true)
            return ([], $"Bài nộp không có tệp {ext} nên không tự kiểm tra được.");
        try
        {
            using var stream = File.OpenRead(path);
            OfficePackage file = app switch { OfficeApp.Word => new WordFile(stream), OfficeApp.Excel => new ExcelFile(stream), _ => new PowerPointFile(stream) };
            return (items.Select(i => CheckOne(file, app, i)).ToList(), null);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            return ([], $"Không đọc được tệp {ext} của học viên để tự kiểm tra.");
        }
    }

    private static AutoCheckResult CheckOne(OfficePackage file, OfficeApp app, GradingChecklist item)
    {
        var rule = Find(item.CheckRule);
        AutoCheckResult Result(bool passed, string? found, string message) =>
            new(item.Id, item.Criterion, rule?.Label ?? item.CheckRule!, passed, null, found, message);
        if (rule is null || rule.App != app) return Result(false, null, "Tiêu chí dùng cách kiểm tra không phù hợp với loại tệp.");
        try
        {
            if (rule.Param == RuleParam.Count)
            {
                var need = int.Parse(item.ExpectedValue!, CultureInfo.InvariantCulture);
                var found = CountOf(file, rule.Key);
                return Result(found >= need, found.ToString(CultureInfo.InvariantCulture), found >= need ? "Đạt yêu cầu." : $"Cần ít nhất {need}, trong tệp có {found}.");
            }
            var (ok, actual) = file switch
            {
                WordFile w => Word(w, rule.Key, item.ExpectedValue),
                PowerPointFile p => Ppt(p, rule.Key, item.ExpectedValue),
                _ => Excel((ExcelFile)file, rule.Key, item.ExpectedValue)
            };
            return Result(ok, actual, ok ? "Đạt yêu cầu." : actual is null ? "Không tìm thấy trong tệp." : $"Chưa đúng yêu cầu (đang là {actual}).");
        }
        // A damaged or unusual file must never break the grading page.
        catch (Exception ex) when (ex is InvalidOperationException or NullReferenceException or KeyNotFoundException or FormatException or ArgumentException or InvalidDataException or OverflowException)
        {
            return Result(false, null, "Không đọc được phần này của tệp.");
        }
    }

    private static int CountOf(OfficePackage file, string key)
    {
        if (file is WordFile w)
        {
            var body = w.Body;
            return key switch
            {
                "WordColumns" => w.Sections.Select(s => s.Element(WordFile.W + "cols")).Select(c => Math.Max(WordFile.Int(c, "num", 1), c?.Elements(WordFile.W + "col").Count() ?? 0)).DefaultIfEmpty(1).Max(),
                "WordHeadings" => w.Paras.Count(p => w.Style(p).StartsWith("heading ", StringComparison.Ordinal) && WordFile.Text(p).Length > 0),
                "WordList" => w.Paras.Count(p => w.List(p).NumId != null || w.Style(p).StartsWith("list ", StringComparison.Ordinal) && w.Style(p) != "list paragraph"),
                "WordTables" => w.Tables.Count,
                "WordImages" => body.Descendants(A + "blip").Count(),
                _ => body.Descendants(WordFile.W + "footnoteReference").Count()
            };
        }
        if (file is PowerPointFile p)
        {
            var slides = p.Slides;
            return key switch
            {
                "PptSlides" => slides.Count,
                "PptTables" => slides.Sum(s => s.Xml.Descendants(A + "tbl").Count()),
                "PptCharts" => slides.Sum(s => p.Rels(s.Path).Count(r => r.Type is "chart" or "chartEx")),
                "PptImages" => slides.Sum(s => s.Xml.Descendants(PowerPointFile.P + "pic").Count()),
                "PptSmartArt" => slides.Sum(s => p.Rels(s.Path).Count(r => r.Type == "diagramData")),
                "PptAnimations" => slides.Count(s => s.Xml.Descendants(PowerPointFile.P + "cTn").Any(c => c.Attribute("presetClass") != null)),
                "PptNotes" => slides.Count(s => p.Linked(s, "notesSlide").Any(n => n.Descendants(PowerPointFile.P + "sp").Any(x => PowerPointFile.Holder(x) == "body" && PowerPointFile.Text(x).Length > 0))),
                "PptSlideNumber" => slides.Count(s => s.Xml.Descendants(A + "fld").Any(f => (string?)f.Attribute("type") == "slidenum")),
                "PptLinks" => slides.Sum(s => s.Xml.Descendants().Count(e => e.Name == A + "hlinkClick" && ((string?)e.Attribute(R + "id") is { Length: > 0 } || (string?)e.Attribute("action") is { Length: > 0 }))),
                _ => p.Pres.Descendants(PowerPointFile.P14 + "section").Count()
            };
        }
        return key switch
        {
            "XlCharts" => file.Parts("xl/charts/chart").Count(),
            "XlPivots" => file.Parts("xl/pivotTables/").Count(),
            _ => file.Parts("xl/tables/").Count()
        };
    }

    // ------------------------------------------------------------------ Word

    private static (bool, string?) Word(WordFile w, string key, string? param)
    {
        var W = WordFile.W;
        IEnumerable<XElement> HeadFoot() => w.Parts("word/header").Concat(w.Parts("word/footer"));
        // Running text: headings, captions and short lines (titles, names) often have their own format.
        var body = w.Paras.Where(p => WordFile.Text(p).Length >= 60 && !w.Style(p).StartsWith("heading", StringComparison.Ordinal) && !p.Ancestors(W + "tbl").Any()).ToList();
        if (body.Count == 0) body = w.Paras.Where(p => WordFile.Text(p).Length > 0).ToList();

        (bool, string?) Most(IEnumerable<(string Value, int Weight, bool Ok)> seen)
        {
            var list = seen.ToList();
            var total = list.Sum(x => x.Weight);
            if (total == 0) return (false, null);
            // 90%: one emphasised word or a code sample does not fail the whole document.
            return (list.Where(x => x.Ok).Sum(x => x.Weight) >= total * 0.9,
                list.Where(x => !x.Ok).GroupBy(x => x.Value).OrderByDescending(g => g.Sum(x => x.Weight)).FirstOrDefault()?.Key ?? list[0].Value);
        }

        switch (key)
        {
            case "WordFont":
                var (name, size) = Font(param);
                return Most(body.SelectMany(p => p.Descendants(W + "r").Select(r => (Run: r, Len: r.Elements(W + "t").Sum(t => t.Value.Trim().Length)))
                    .Where(x => x.Len > 0).Select(x =>
                    {
                        var f = RunFont(w, p, x.Run);
                        var s = RunSize(w, p, x.Run);
                        return ($"{f} {s.ToString("0.#", CultureInfo.InvariantCulture)}", x.Len, f.Equals(name, StringComparison.OrdinalIgnoreCase) && (size is null || Math.Abs(s - size.Value) < 0.01));
                    })));
            case "WordAlign":
                var wanted = Aligns[Norm(param).ToLowerInvariant()];
                return Most(body.Select(p =>
                {
                    var jc = WordFile.Val(ParaProp(w, p, "jc")) ?? "left";
                    return (Aligns.FirstOrDefault(a => a.Value.Contains(jc)).Key ?? jc, 1, wanted.Contains(jc));
                }));
            case "WordLineSpacing":
                return Most(body.Select(p =>
                {
                    var line = SpacingLine(w, p);
                    return (line is { } l ? l.ToString("0.##", CultureInfo.InvariantCulture) : "khoảng cách cố định", 1, line is { } v && Math.Abs(v - Num(param)!.Value) < 0.03);
                }));
            case "WordMargins":
                var need = Margins(param)!;
                var bad = w.Sections.Select(s => s.Element(W + "pgMar")).FirstOrDefault(m => need.Any(n => Math.Abs(WordFile.Int(m, n.Key) / 567.0 - n.Value) > 0.06));
                var show = bad ?? w.Sections.Select(s => s.Element(W + "pgMar")).FirstOrDefault();
                return (w.Sections.Count > 0 && bad is null, show is null ? null
                    : string.Join("; ", need.Keys.Select(k => $"{MarginNames.First(m => m.Value == k).Key}={(WordFile.Int(show, k) / 567.0).ToString("0.##", CultureInfo.InvariantCulture)}")));
            case "WordLandscape":
                return (w.Sections.Any(s => (string?)s.Element(W + "pgSz")?.Attribute(W + "orient") == "landscape"), null);
            case "WordToc":
                return (w.HasField(w.Body, "TOC"), null);
            case "WordPageNumber":
                return (HeadFoot().Any(h => w.HasField(h, "PAGE")), null);
            case "WordHeader":
                return (HeadFoot().Any(h => Contains(WordFile.Text(h), param)), null);
            default:
                return (Contains(WordFile.Text(w.Body), param) || w.Paras.Any(p => Contains(WordFile.Text(p), param)), null);
        }
    }

    private static bool Contains(string text, string? part) => text.Contains(Norm(part), StringComparison.OrdinalIgnoreCase);

    /// <summary>The style of a paragraph, then the styles it is based on.</summary>
    private static IEnumerable<XElement> StyleChain(WordFile w, string type, string? id)
    {
        var W = WordFile.W;
        var styles = w.Part("word/styles.xml")?.Elements(W + "style").Where(s => (string?)s.Attribute(W + "type") == type).ToList() ?? [];
        var style = styles.FirstOrDefault(s => (string?)s.Attribute(W + "styleId") == id)
                    ?? styles.FirstOrDefault(s => On(s, W + "default") && s.Attribute(W + "default") != null);
        for (var depth = 0; style != null && depth < 20; depth++)
        {
            yield return style;
            var based = WordFile.Val(style.Element(W + "basedOn"));
            style = based is null ? null : styles.FirstOrDefault(s => (string?)s.Attribute(W + "styleId") == based);
        }
    }

    private static IEnumerable<XElement> ParaStyles(WordFile w, XElement p) => StyleChain(w, "paragraph", WordFile.Val(WordFile.Prop(p, "pStyle")));

    private static XElement? ParaProp(WordFile w, XElement p, string name) =>
        WordFile.Prop(p, name) ?? ParaStyles(w, p).Select(s => WordFile.Prop(s, name)).FirstOrDefault(x => x != null)
        ?? w.Part("word/styles.xml")?.Element(WordFile.W + "docDefaults")?.Element(WordFile.W + "pPrDefault")?.Element(WordFile.W + "pPr")?.Element(WordFile.W + name);

    /// <summary>Line spacing as a multiple of single spacing; null when it is an exact height.</summary>
    private static double? SpacingLine(WordFile w, XElement p)
    {
        var W = WordFile.W;
        var all = new[] { WordFile.Prop(p, "spacing") }.Concat(ParaStyles(w, p).Select(s => WordFile.Prop(s, "spacing")))
            .Append(w.Part("word/styles.xml")?.Element(W + "docDefaults")?.Element(W + "pPrDefault")?.Element(W + "pPr")?.Element(W + "spacing"));
        // "line" is inherited separately from "before" / "after".
        var set = all.FirstOrDefault(s => s?.Attribute(W + "line") != null);
        if (set is null) return 1;
        return (string?)set.Attribute(W + "lineRule") is "exact" or "atLeast" ? null : WordFile.Int(set, "line") / 240.0;
    }

    private static IEnumerable<XElement?> RunProps(WordFile w, XElement p, XElement run)
    {
        var W = WordFile.W;
        yield return run.Element(W + "rPr");
        if (WordFile.Val(run.Element(W + "rPr")?.Element(W + "rStyle")) is { } charStyle)
            foreach (var s in StyleChain(w, "character", charStyle)) yield return s.Element(W + "rPr");
        foreach (var s in ParaStyles(w, p)) yield return s.Element(W + "rPr");
        yield return w.Part("word/styles.xml")?.Element(W + "docDefaults")?.Element(W + "rPrDefault")?.Element(W + "rPr");
    }

    private static string RunFont(WordFile w, XElement p, XElement run)
    {
        var W = WordFile.W;
        foreach (var f in RunProps(w, p, run).Select(x => x?.Element(W + "rFonts")).OfType<XElement>())
        {
            if ((string?)f.Attribute(W + "asciiTheme") is { } theme)
            {
                var scheme = w.Part("word/theme/theme1.xml")?.Descendants(A + (theme.StartsWith("major", StringComparison.Ordinal) ? "majorFont" : "minorFont")).FirstOrDefault();
                return (string?)scheme?.Element(A + "latin")?.Attribute("typeface") ?? "?";
            }
            if ((string?)f.Attribute(W + "ascii") is { } name) return name;
        }
        return "Times New Roman"; // default of the file format
    }

    private static double RunSize(WordFile w, XElement p, XElement run) =>
        RunProps(w, p, run).Select(x => x?.Element(WordFile.W + "sz")).Where(x => x != null).Select(x => WordFile.Int(x, "val") / 2.0).DefaultIfEmpty(10).First();

    // ------------------------------------------------------------------ PowerPoint, Excel

    private static (bool, string?) Ppt(PowerPointFile p, string key, string? param)
    {
        var slides = p.Slides;
        List<int> Missing(Func<PowerPointFile.Slide, bool> has) => slides.Select((s, i) => (s, i)).Where(x => !has(x.s)).Select(x => x.i + 1).ToList();
        switch (key)
        {
            case "PptTitles":
                var untitled = Missing(s => s.Title.Length > 0);
                return (slides.Count > 0 && untitled.Count == 0, untitled.Count == 0 ? "đủ" : "thiếu ở slide " + string.Join(", ", untitled));
            case "PptTransitions":
                // Newer effects (Morph...) are written inside mc:AlternateContent, so look at any depth.
                var still = Missing(s => s.Xml.Descendants(PowerPointFile.P + "transition").Any(t => t.Elements().Any() || t.Attributes().Any()));
                return (slides.Count > 0 && still.Count == 0, still.Count == 0 ? "đủ" : "thiếu ở slide " + string.Join(", ", still));
            default:
                return (slides.Any(s => Contains(PowerPointFile.Text(s.Xml), param)), null);
        }
    }

    private static (bool, string?) Excel(ExcelFile x, string key, string? param)
    {
        var S = ExcelFile.S;
        var sheets = x.Parts("xl/worksheets/sheet").ToList();
        return key switch
        {
            // New functions are stored with a prefix: _xlfn.XLOOKUP( , _xlfn._xlws.FILTER(
            "XlFunction" => (sheets.SelectMany(s => s.Descendants(S + "f")).Any(f => System.Text.RegularExpressions.Regex.IsMatch(f.Value,
                $@"(?<![A-Z0-9_]){System.Text.RegularExpressions.Regex.Escape(Norm(param).TrimStart('=').TrimEnd('(', ')'))}\(",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase)), null),
            "XlCondFormat" => (sheets.Any(s => s.Descendants(S + "conditionalFormatting").Any()), null),
            "XlValidation" => (sheets.Any(s => s.Descendants().Any(e => e.Name.LocalName == "dataValidation")), null),
            _ => (sheets.Any(s => s.Descendants(S + "pane").Any(p => (string?)p.Attribute("state") is "frozen" or "frozenSplit")), null)
        };
    }
}
