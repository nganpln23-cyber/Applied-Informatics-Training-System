using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace AppliedInformaticsTraining.Web.OfficeExams;

/// <summary>
/// Read-only view of an Office file (.docx / .xlsx / .pptx is a zip of XML parts), used to check exam tasks.
/// The file comes from a learner: sizes are limited, DTDs are refused and nothing in it is ever executed.
/// </summary>
public class OfficePackage
{
    private const int MaxParts = 3000;
    private const long MaxXmlBytes = 60_000_000;

    private readonly Dictionary<string, XDocument> xml = new(StringComparer.OrdinalIgnoreCase);

    public static readonly XNamespace Mc = "http://schemas.openxmlformats.org/markup-compatibility/2006";
    public static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    public static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    public static readonly XNamespace C = "http://schemas.openxmlformats.org/drawingml/2006/chart";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";

    /// <exception cref="InvalidDataException">The stream is not a readable Office file.</exception>
    public OfficePackage(Stream stream)
    {
        try
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count > MaxParts) throw new InvalidDataException("Too many parts");
            long total = 0;
            foreach (var entry in zip.Entries)
            {
                if (!entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) && !entry.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)) continue;
                using var part = entry.Open();
                using var copy = new MemoryStream();
                var buffer = new byte[81920];
                for (int n; (n = part.Read(buffer)) > 0;)
                {
                    // Counted while unpacking: the sizes written in the zip cannot be trusted.
                    if ((total += n) > MaxXmlBytes) throw new InvalidDataException("Too large");
                    copy.Write(buffer, 0, n);
                }
                copy.Position = 0;
                using var reader = XmlReader.Create(copy, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
                var doc = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
                // Office writes a second, simplified copy of new features for old versions: ignore it.
                doc.Descendants(Mc + "Fallback").ToList().ForEach(e => e.Remove());
                xml[entry.FullName.Replace('\\', '/')] = doc;
            }
        }
        catch (Exception ex) when (ex is XmlException or InvalidDataException or IOException or NotSupportedException)
        {
            throw new InvalidDataException("Không đọc được tệp Office.", ex);
        }
    }

    public bool Has(string path) => xml.ContainsKey(path);

    public XElement? Part(string path) => xml.GetValueOrDefault(path)?.Root;

    /// <summary>Parts of a folder, e.g. Parts("word/header").</summary>
    public IEnumerable<XElement> Parts(string prefix) =>
        xml.Where(p => p.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !p.Key.EndsWith(".rels")).OrderBy(p => p.Key).Select(p => p.Value.Root!);

    /// <summary>Relationships of a part: id, type (last segment), target (full part path, or the URL of an external link).</summary>
    public IEnumerable<(string Id, string Type, string Target)> Rels(string path)
    {
        var slash = path.LastIndexOf('/');
        var dir = slash < 0 ? "" : path[..slash];
        var root = Part($"{dir}/_rels/{path[(slash + 1)..]}.rels");
        if (root is null) yield break;
        foreach (var r in root.Elements(Rel + "Relationship"))
        {
            var target = (string?)r.Attribute("Target") ?? "";
            if ((string?)r.Attribute("TargetMode") != "External") target = Resolve(dir, target);
            yield return ((string?)r.Attribute("Id") ?? "", ((string?)r.Attribute("Type") ?? "").Split('/')[^1], target);
        }
    }

    private static string Resolve(string dir, string target)
    {
        if (target.StartsWith('/')) return target[1..];
        var parts = dir.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        foreach (var s in target.Split('/'))
        {
            if (s == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); }
            else if (s != ".") parts.Add(s);
        }
        return string.Join('/', parts);
    }

    /// <summary>Title in File > Info.</summary>
    public string Title => Norm(Part("docProps/core.xml")?.Element(Dc + "title")?.Value);

    /// <summary>Is a text anywhere in the file? Used to notice that the file of another project was uploaded.</summary>
    public bool Mentions(string text) => xml.Values.Any(d => Norm(d.Root!.Value).Contains(Norm(text)));

    /// <summary>Same letters whatever the keyboard: composed Vietnamese, plain spaces, one space between words.</summary>
    public static string Norm(string? s) =>
        string.Join(' ', (s ?? "").Normalize(NormalizationForm.FormC).Split([' ', '\u00A0', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));

    public static bool Same(string? a, string? b) => Norm(a) == Norm(b);

    public static bool On(XElement? e, XName val) => e != null && (string?)e.Attribute(val) is not ("0" or "false" or "off");

    protected static bool IsTrue(string? v) => v is "1" or "true" or "on";
}

/// <summary>Word document.</summary>
public class WordFile(Stream s) : OfficePackage(s)
{
    public static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    public static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace W14 = "http://schemas.microsoft.com/office/word/2010/wordml";
    private static readonly XNamespace W15 = "http://schemas.microsoft.com/office/word/2012/wordml";

    public XElement Doc => Part("word/document.xml") ?? throw new InvalidDataException();
    public XElement Body => Doc.Element(W + "body")!;
    public List<XElement> Paras => Body.Descendants(W + "p").ToList();
    public List<XElement> Tables => Body.Descendants(W + "tbl").ToList();
    public List<XElement> Sections => Body.Descendants(W + "sectPr").ToList();

    public static string Text(XElement e) =>
        Norm(string.Concat(e.Descendants().Select(x => x.Name == W + "t" ? x.Value : x.Name == W + "tab" && x.Parent?.Name == W + "r" || x.Name == W + "br" ? " " : "")));

    public XElement Para(string contains) => Paras.First(p => Text(p).Contains(Norm(contains)));
    public static int Int(XElement? e, string attr, int none = 0) => int.TryParse((string?)e?.Attribute(W + attr), out var v) ? v : none;
    public static string? Val(XElement? e) => (string?)e?.Attribute(W + "val");
    public static bool Near(int a, int b, int by) => Math.Abs(a - b) <= by;
    public static XElement? Prop(XElement p, string name) => p.Element(W + "pPr")?.Element(W + name);

    /// <summary>Name of the style of a paragraph or table: built-in names stay in English in every language of Word.</summary>
    public string Style(XElement e)
    {
        var id = Val(e.Element(W + "pPr")?.Element(W + "pStyle") ?? e.Element(W + "tblPr")?.Element(W + "tblStyle"));
        var style = Part("word/styles.xml")?.Elements(W + "style").FirstOrDefault(x => (string?)x.Attribute(W + "styleId") == id);
        return (Val(style?.Element(W + "name")) ?? id ?? "").ToLowerInvariant();
    }

    /// <summary>Number format of a list paragraph ("decimal", "bullet"...); null when it is not in a list.</summary>
    public (string? Format, string? NumId) List(XElement p)
    {
        var id = Val(Prop(p, "numPr")?.Element(W + "numId"));
        if (id is null or "0") return (null, null);
        var numbering = Part("word/numbering.xml");
        var num = numbering?.Elements(W + "num").FirstOrDefault(n => (string?)n.Attribute(W + "numId") == id);
        var abs = numbering?.Elements(W + "abstractNum").FirstOrDefault(n => (string?)n.Attribute(W + "abstractNumId") == Val(num?.Element(W + "abstractNumId")));
        return (Val(abs?.Elements(W + "lvl").FirstOrDefault(l => (string?)l.Attribute(W + "ilvl") == "0")?.Element(W + "numFmt")), id);
    }

    public bool HasField(XElement root, string code) =>
        root.Descendants(W + "instrText").GroupBy(i => i.Ancestors(W + "p").First()).Select(g => string.Concat(g.Select(i => i.Value)))
            .Concat(root.Descendants(W + "fldSimple").Select(f => (string?)f.Attribute(W + "instr") ?? ""))
            .Any(t => t.Trim().Split(' ')[0].Equals(code, StringComparison.OrdinalIgnoreCase));

    public static List<string> Row(XElement tr) => tr.Elements(W + "tc").Select(Text).ToList();
    public static List<XElement> Rows(XElement tbl) => tbl.Elements(W + "tr").ToList();
    public XElement Table(string contains) => Tables.First(t => Text(t).Contains(Norm(contains)));

    /// <summary>Comments of an author and whether each one is marked as resolved.</summary>
    public List<bool> CommentsBy(string author)
    {
        var done = Part("word/commentsExtended.xml")?.Elements(W15 + "commentEx").Where(c => IsTrue((string?)c.Attribute(W15 + "done")))
            .Select(c => (string?)c.Attribute(W15 + "paraId")).ToHashSet() ?? [];
        return (Part("word/comments.xml")?.Elements(W + "comment") ?? []).Where(c => (string?)c.Attribute(W + "author") == author)
            .Select(c => c.Elements(W + "p").Any(p => done.Contains((string?)p.Attribute(W14 + "paraId")))).ToList();
    }
}

/// <summary>Excel workbook. Results of formulas are read from the values Excel saved next to them.</summary>
public class ExcelFile(Stream s) : OfficePackage(s)
{
    public static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    public static readonly XNamespace Xdr = "http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing";

    public sealed record Cell(string? Formula, string Value, int Style)
    {
        public double? Number => double.TryParse(Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
        public bool Uses(params string[] functions) => Formula != null && functions.Any(f => System.Text.RegularExpressions.Regex.IsMatch(Formula, $@"(?<![A-Z0-9_]){f}\(", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        public bool Is(double expected) => Number is { } n && Math.Abs(n - expected) < 0.005;
    }

    private static readonly Cell Empty = new(null, "", 0);
    private readonly Dictionary<string, Dictionary<string, Cell>> cells = [];

    private XElement Book => Part("xl/workbook.xml") ?? throw new InvalidDataException();

    public string SheetPath(string name)
    {
        var id = (string?)Book.Descendants(S + "sheet").First(x => Same((string?)x.Attribute("name"), name)).Attribute(R + "id");
        return Rels("xl/workbook.xml").First(r => r.Id == id).Target;
    }

    public XElement Sheet(string name) => Part(SheetPath(name))!;

    /// <summary>Parts linked from a sheet, directly or through its drawing, e.g. Linked("Kho", "table") or Linked("ChiPhi", "drawing", "chart").</summary>
    public List<XElement> Linked(string sheet, params string[] types)
    {
        IEnumerable<string> paths = [SheetPath(sheet)];
        foreach (var type in types) paths = paths.SelectMany(Rels).Where(r => r.Type == type).Select(r => r.Target).ToList();
        return paths.Select(Part).OfType<XElement>().ToList();
    }

    public Cell this[string sheet, string address] => Cells(sheet).GetValueOrDefault(address, Empty);

    private Dictionary<string, Cell> Cells(string sheet)
    {
        if (cells.TryGetValue(sheet, out var map)) return map;
        var strings = Part("xl/sharedStrings.xml")?.Elements(S + "si").Select(si => string.Concat(si.Descendants(S + "t").Where(t => t.Parent!.Name != S + "rPh").Select(t => t.Value))).ToList() ?? [];
        var shared = new Dictionary<string, string>();
        map = [];
        foreach (var c in Sheet(sheet).Descendants(S + "c"))
        {
            var f = c.Element(S + "f");
            var formula = f?.Value;
            if ((string?)f?.Attribute("t") == "shared" && (string?)f?.Attribute("si") is { } si)
            {
                if (formula!.Length > 0) shared[si] = formula; else formula = shared.GetValueOrDefault(si);
            }
            var v = c.Element(S + "v")?.Value ?? "";
            var value = (string?)c.Attribute("t") switch
            {
                "s" when int.TryParse(v, out var i) && i >= 0 && i < strings.Count => strings[i],
                "inlineStr" => string.Concat(c.Descendants(S + "t").Select(t => t.Value)),
                _ => v
            };
            map[(string?)c.Attribute("r") ?? ""] = new Cell(string.IsNullOrEmpty(formula) ? null : formula, value, (int?)c.Attribute("s") ?? 0);
        }
        return cells[sheet] = map;
    }

    /// <summary>Workbook name (or built-in one like _xlnm.Print_Area of a sheet) without $ and quotes, e.g. "Diem!E2:E16".</summary>
    public string? Name(string name, string? sheet = null)
    {
        var index = sheet is null ? -1 : Book.Descendants(S + "sheet").ToList().FindIndex(x => Same((string?)x.Attribute("name"), sheet));
        return Book.Descendants(S + "definedName").FirstOrDefault(d => string.Equals((string?)d.Attribute("name"), name, StringComparison.OrdinalIgnoreCase)
            && (sheet is null || (int?)d.Attribute("localSheetId") == index))?.Value.Replace("$", "").Replace("'", "");
    }

    public XElement? Format(int style) => Part("xl/styles.xml")?.Element(S + "cellXfs")?.Elements(S + "xf").ElementAtOrDefault(style);

    public string? NumberFormat(int style)
    {
        var id = (string?)Format(style)?.Attribute("numFmtId");
        return (string?)Part("xl/styles.xml")?.Descendants(S + "numFmt").FirstOrDefault(n => (string?)n.Attribute("numFmtId") == id)?.Attribute("formatCode") ?? id;
    }

    /// <summary>Title of a chart as plain text.</summary>
    public static string ChartTitle(XElement chart) =>
        Norm(string.Concat(chart.Element(C + "chart")?.Element(C + "title")?.Descendants(A + "t").Select(t => t.Value) ?? []));
}

/// <summary>PowerPoint presentation.</summary>
public class PowerPointFile(Stream s) : OfficePackage(s)
{
    public static readonly XNamespace P = "http://schemas.openxmlformats.org/presentationml/2006/main";
    public static readonly XNamespace P14 = "http://schemas.microsoft.com/office/powerpoint/2010/main";

    public XElement Pres => Part("ppt/presentation.xml") ?? throw new InvalidDataException();

    public sealed record Slide(string Id, string RelId, string Path, XElement Xml)
    {
        public IEnumerable<XElement> Shapes => Xml.Descendants(P + "sp").Concat(Xml.Descendants(P + "pic")).Concat(Xml.Descendants(P + "graphicFrame"));
        public string Title => Text(Shapes.FirstOrDefault(s => Holder(s) is "title" or "ctrTitle"));
        public XElement Shape(string text) => Shapes.First(s => Text(s) == Norm(text));
        public XElement Body => Shapes.First(s => s.Name == P + "sp" && s.Descendants(P + "ph").Any() && Holder(s) is null or "body" or "obj");
    }

    /// <summary>Slides in the order of the show.</summary>
    public List<Slide> Slides
    {
        get
        {
            var rels = Rels("ppt/presentation.xml").ToDictionary(r => r.Id, r => r.Target);
            return Pres.Descendants(P + "sldId").Where(s => s.Parent!.Name == P + "sldIdLst").Select(s =>
            {
                var rid = (string)s.Attribute(R + "id")!;
                return new Slide((string)s.Attribute("id")!, rid, rels[rid], Part(rels[rid])!);
            }).ToList();
        }
    }

    public Slide SlideOf(string title) => Slides.First(s => s.Title == Norm(title));

    /// <summary>Parts linked from a slide, e.g. Linked(slide, "chart").</summary>
    public List<XElement> Linked(Slide slide, string type) => Rels(slide.Path).Where(r => r.Type == type).Select(r => Part(r.Target)).OfType<XElement>().ToList();

    public static string? Holder(XElement shape) => (string?)shape.Descendants(P + "ph").FirstOrDefault()?.Attribute("type");
    public static string Text(XElement? e) => Norm(string.Join(' ', e?.Descendants(A + "p").Select(p => string.Concat(p.Descendants(A + "t").Select(t => t.Value))) ?? []));
    public static string ShapeId(XElement shape) => (string?)shape.Descendants(P + "cNvPr").FirstOrDefault()?.Attribute("id") ?? "";

    /// <summary>Left, top, width, height in EMU.</summary>
    public static (long X, long Y, long W, long H) Frame(XElement shape)
    {
        var f = shape.Descendants(A + "xfrm").First();
        long V(string e, string a) => (long)f.Element(A + e)!.Attribute(a)!;
        return (V("off", "x"), V("off", "y"), V("ext", "cx"), V("ext", "cy"));
    }

    /// <summary>Animation effects of a shape.</summary>
    public static List<XElement> Effects(Slide slide, XElement shape) => slide.Xml.Descendants(P + "cTn")
        .Where(c => c.Attribute("presetClass") != null && c.Descendants(P + "spTgt").Any(t => (string?)t.Attribute("spid") == ShapeId(shape))).ToList();
}
