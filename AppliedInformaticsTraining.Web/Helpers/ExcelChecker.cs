using System.Globalization;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Result of the automatic check of one grading criterion.</summary>
public record AutoCheckResult(int ChecklistId, string Criterion, string Cell, bool Passed, string? ActualFormula,
    string? ActualValue, string Message);

/// <summary>
/// Excel answers (uploaded .xlsx or the online spreadsheet) read and checked with ClosedXML (MIT).
/// A criterion with <see cref="GradingChecklist.CheckCell"/> is checked automatically:
///  - the formula of the cell is compared with <see cref="GradingChecklist.ExpectedFormula"/> (see <see cref="NormalizeFormula"/>);
///  - the value computed by ClosedXML's calculation engine is compared with <see cref="GradingChecklist.ExpectedValue"/>.
/// </summary>
public static class ExcelChecker
{
    public const int MaxRows = 200;
    public const int MaxCols = 30;
    private const int MaxCellLength = 1000;
    public const int MaxSheetJsonLength = 1_000_000;

    // ------------------------------------------------------------------ formula text

    /// <summary>
    /// Canonical form used to compare two formulas: no leading "=", no spaces, no "$" (absolute references),
    /// ";" (Vietnamese / European Excel) read as ",", upper case outside "text" literals.
    /// "=sum( $B$2 : D2 )" and "SUM(B2:D2)" give the same result.
    /// </summary>
    public static string NormalizeFormula(string? formula)
    {
        if (string.IsNullOrWhiteSpace(formula)) return string.Empty;
        var f = formula.Trim();
        if (f.StartsWith('=')) f = f[1..];
        var sb = new StringBuilder(f.Length);
        var inString = false;
        foreach (var c in f)
        {
            if (c == '"') { inString = !inString; sb.Append(c); continue; }
            if (inString) { sb.Append(c); continue; }
            if (char.IsWhiteSpace(c) || c == '$') continue;
            sb.Append(c == ';' ? ',' : char.ToUpperInvariant(c));
        }
        return sb.ToString();
    }

    /// <summary>True when <paramref name="actual"/> matches one of the forms of <paramref name="expected"/> ("A || B").</summary>
    public static bool FormulaMatches(string? actual, string? expected)
    {
        var a = NormalizeFormula(actual);
        if (a.Length == 0 || string.IsNullOrWhiteSpace(expected)) return false;
        return expected.Split("||", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(e => NormalizeFormula(e) == a);
    }

    /// <summary>Formula as typed by a learner, made acceptable to the engine (";" separators become ",").</summary>
    private static string ForEngine(string formula)
    {
        var sb = new StringBuilder(formula.Length);
        var inString = false;
        foreach (var c in formula.TrimStart('='))
        {
            if (c == '"') inString = !inString;
            sb.Append(!inString && c == ';' ? ',' : c);
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ online sheet JSON

    private sealed record SheetJson(List<List<string?>>? Cells);

    /// <summary>Validates the JSON of the online spreadsheet. Returns null JSON when every cell is empty.</summary>
    public static (bool Ok, string? Json, string? Error) ValidateSheet(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (true, null, null);
        if (raw.Length > MaxSheetJsonLength) return (false, null, "Bảng tính quá lớn.");
        var grid = ParseGrid(raw);
        if (grid == null) return (false, null, "Dữ liệu bảng tính không hợp lệ.");
        if (grid.Count > MaxRows || grid.Any(r => r.Count > MaxCols))
            return (false, null, $"Bảng tính tối đa {MaxRows} dòng và {MaxCols} cột.");
        if (grid.Any(r => r.Any(c => c?.Length > MaxCellLength)))
            return (false, null, $"Mỗi ô tối đa {MaxCellLength} ký tự.");

        // Trim trailing empty rows / columns so the stored JSON stays small.
        var rows = grid.Select(r => r.Select(c => c ?? "").ToList()).ToList();
        while (rows.Count > 0 && rows[^1].All(string.IsNullOrWhiteSpace)) rows.RemoveAt(rows.Count - 1);
        if (rows.Count == 0) return (true, null, null);
        var width = rows.Max(r => r.FindLastIndex(c => !string.IsNullOrWhiteSpace(c)) + 1);
        rows = rows.Select(r => r.Take(width).Concat(Enumerable.Repeat("", Math.Max(0, width - r.Count))).ToList()).ToList();
        return (true, JsonSerializer.Serialize(new { cells = rows }), null);
    }

    public static List<List<string?>>? ParseGrid(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("cells", out var cells) || cells.ValueKind != JsonValueKind.Array) return null;
            var grid = new List<List<string?>>();
            foreach (var row in cells.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array) return null;
                grid.Add(row.EnumerateArray().Select(c => c.ValueKind switch
                {
                    JsonValueKind.String => c.GetString(),
                    JsonValueKind.Number => c.GetRawText(),
                    JsonValueKind.True => "TRUE",
                    JsonValueKind.False => "FALSE",
                    _ => null
                }).ToList());
                if (grid.Count > MaxRows + 1) return grid;
            }
            return grid;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Builds a one-sheet workbook ("Sheet1") from the online spreadsheet JSON.</summary>
    public static XLWorkbook FromSheet(string json)
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Sheet1");
        var grid = ParseGrid(json) ?? [];
        for (var r = 0; r < Math.Min(grid.Count, MaxRows); r++)
        {
            for (var c = 0; c < Math.Min(grid[r].Count, MaxCols); c++)
            {
                var v = grid[r][c];
                if (string.IsNullOrWhiteSpace(v)) continue;
                var cell = ws.Cell(r + 1, c + 1);
                v = v.Trim();
                if (v.StartsWith('=') && v.Length > 1)
                {
                    try { cell.FormulaA1 = ForEngine(v); }
                    catch (Exception) { cell.Value = v; }
                }
                else if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) cell.Value = d;
                else cell.Value = v;
            }
        }
        return wb;
    }

    /// <summary>Opens an uploaded .xlsx; null when the file is not a readable workbook.</summary>
    public static XLWorkbook? FromFile(string fullPath)
    {
        try { return new XLWorkbook(fullPath); }
        catch (Exception) { return null; }
    }

    /// <summary>First worksheet of a workbook as a grid (formulas as "=..."), for the online spreadsheet's starting data.</summary>
    public static string ToSheetJson(XLWorkbook wb)
    {
        var ws = wb.Worksheets.First();
        var used = ws.RangeUsed();
        var rows = new List<List<string>>();
        if (used != null)
        {
            var lastRow = Math.Min(used.LastRow().RowNumber(), MaxRows);
            var lastCol = Math.Min(used.LastColumn().ColumnNumber(), MaxCols);
            for (var r = 1; r <= lastRow; r++)
            {
                var row = new List<string>();
                for (var c = 1; c <= lastCol; c++)
                {
                    var cell = ws.Cell(r, c);
                    row.Add(cell.HasFormula ? "=" + cell.FormulaA1 : CellText(cell.CachedValue));
                }
                rows.Add(row);
            }
        }
        return JsonSerializer.Serialize(new { cells = rows });
    }

    /// <summary>The online spreadsheet as a real .xlsx file (download for the grader / the learner).</summary>
    public static byte[] ToXlsx(string json)
    {
        using var wb = FromSheet(json);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // ------------------------------------------------------------------ checking

    public static IReadOnlyList<AutoCheckResult> Check(XLWorkbook wb, IEnumerable<GradingChecklist> checklists)
    {
        var results = new List<AutoCheckResult>();
        foreach (var item in checklists.Where(c => !string.IsNullOrWhiteSpace(c.CheckCell)).OrderBy(c => c.OrderIndex))
        {
            results.Add(CheckOne(wb, item));
        }
        return results;
    }

    private static AutoCheckResult CheckOne(XLWorkbook wb, GradingChecklist item)
    {
        var address = item.CheckCell!.Trim().Replace("$", "");
        IXLWorksheet? ws = wb.Worksheets.FirstOrDefault();
        var cellRef = address;
        var bang = address.LastIndexOf('!');
        if (bang > 0)
        {
            var sheetName = address[..bang].Trim('\'');
            cellRef = address[(bang + 1)..];
            ws = wb.Worksheets.FirstOrDefault(w => string.Equals(w.Name, sheetName, StringComparison.OrdinalIgnoreCase));
        }

        AutoCheckResult Fail(string message, string? f = null, string? v = null) =>
            new(item.Id, item.Criterion, address, false, f, v, message);

        if (ws == null) return Fail("Không tìm thấy trang tính của ô cần kiểm tra.");
        IXLCell cell;
        try { cell = ws.Cell(cellRef.ToUpperInvariant()); }
        catch (Exception) { return Fail($"Địa chỉ ô \"{address}\" không hợp lệ (hãy sửa tiêu chí)."); }

        var formula = cell.HasFormula ? "=" + cell.FormulaA1 : null;
        string? value;
        XLCellValue raw;
        try
        {
            raw = cell.Value; // evaluates the formula with ClosedXML's engine
            value = CellText(raw);
        }
        catch (Exception)
        {
            raw = Blank.Value;
            value = null;
        }

        if (!string.IsNullOrWhiteSpace(item.ExpectedFormula))
        {
            if (formula == null) return Fail($"Ô {address} chưa có công thức.", null, value);
            if (!FormulaMatches(formula, item.ExpectedFormula)) return Fail($"Công thức ở ô {address} chưa đúng yêu cầu.", formula, value);
        }

        if (!string.IsNullOrWhiteSpace(item.ExpectedValue))
        {
            if (value == null) return Fail($"Không tính được giá trị ô {address} (công thức lỗi?).", formula, null);
            if (!ValueMatches(raw, item.ExpectedValue))
                return Fail($"Kết quả ô {address} chưa đúng (đang là {value}).", formula, value);
        }
        else if (string.IsNullOrWhiteSpace(item.ExpectedFormula) && cell.IsEmpty())
        {
            return Fail($"Ô {address} đang trống.");
        }

        return new AutoCheckResult(item.Id, item.Criterion, address, true, formula, value, $"Ô {address} đạt yêu cầu.");
    }

    private static bool ValueMatches(XLCellValue actual, string expected)
    {
        expected = expected.Trim();
        if (actual.IsNumber || actual.IsDateTime || actual.IsTimeSpan)
        {
            var a = actual.IsNumber ? actual.GetNumber() : actual.IsDateTime ? actual.GetDateTime().ToOADate() : actual.GetTimeSpan().TotalDays;
            if (double.TryParse(expected, NumberStyles.Float, CultureInfo.InvariantCulture, out var e)
                || double.TryParse(expected, NumberStyles.Float, CultureInfo.GetCultureInfo("vi-VN"), out e))
                return Math.Abs(a - e) <= 0.005 + Math.Abs(e) * 1e-9;
            return false;
        }
        if (actual.IsBoolean) return string.Equals(actual.GetBoolean() ? "TRUE" : "FALSE", expected, StringComparison.OrdinalIgnoreCase);
        if (actual.IsText) return string.Equals(actual.GetText().Trim(), expected, StringComparison.OrdinalIgnoreCase);
        return false;
    }

    private static string CellText(XLCellValue v) =>
        v.IsBlank ? "" :
        v.IsNumber ? v.GetNumber().ToString("0.##########", CultureInfo.InvariantCulture) :
        v.IsBoolean ? (v.GetBoolean() ? "TRUE" : "FALSE") :
        v.IsError ? v.GetError().ToString() :
        v.IsDateTime ? v.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) :
        v.ToString(CultureInfo.InvariantCulture);
}
