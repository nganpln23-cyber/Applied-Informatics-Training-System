using ClosedXML.Excel;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Writes plain tables to an .xlsx workbook. Text is always stored as text, so it can never run as a formula.</summary>
public static class ExcelTables
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public sealed record Sheet(string Name, IReadOnlyList<string> Headers, IEnumerable<object?[]> Rows);

    public static byte[] Build(params Sheet[] sheets)
    {
        using var book = new XLWorkbook();
        foreach (var sheet in sheets) Add(book, sheet);
        return ToBytes(book);
    }

    public static IXLWorksheet Add(XLWorkbook book, Sheet sheet)
    {
        var ws = book.AddWorksheet(sheet.Name);
        for (var c = 0; c < sheet.Headers.Count; c++) ws.Cell(1, c + 1).SetValue(sheet.Headers[c]);
        var header = ws.Range(1, 1, 1, sheet.Headers.Count);
        header.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml("#1E63C4"));
        var row = 2;
        foreach (var values in sheet.Rows)
        {
            for (var c = 0; c < values.Length; c++)
            {
                var cell = ws.Cell(row, c + 1);
                switch (values[c])
                {
                    case null: break;
                    case DateTime d:
                        cell.SetValue(d);
                        cell.Style.DateFormat.Format = d.TimeOfDay == TimeSpan.Zero ? "dd/mm/yyyy" : "dd/mm/yyyy hh:mm";
                        break;
                    case int or double or decimal: cell.SetValue(Convert.ToDouble(values[c])); break;
                    default: cell.SetValue(values[c]!.ToString()); break;
                }
            }
            row++;
        }
        ws.SheetView.FreezeRows(1);
        // Widths are set from the text length: measuring fonts is slow and needs fonts on the server.
        for (var c = 1; c <= sheet.Headers.Count; c++)
        {
            var longest = ws.Column(c).CellsUsed().Take(200).Select(x => x.GetString().Length).DefaultIfEmpty(8).Max();
            ws.Column(c).Width = Math.Clamp(longest + 3, 10, 60);
            if (longest > 57) ws.Column(c).Style.Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Top);
        }
        if (row > 2) ws.Range(1, 1, row - 1, sheet.Headers.Count).SetAutoFilter();
        return ws;
    }

    public static byte[] ToBytes(XLWorkbook book)
    {
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}
