using System.Reflection;
using AppliedInformaticsTraining.Web.ViewModels.Exams;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Result slip and certificate of a graded exam attempt as PDF (A07), drawn with PDFsharp.</summary>
public static class ExamPdf
{
    private const string Font = "Be Vietnam Pro";
    private static readonly XColor Blue = XColor.FromArgb(0x1E, 0x63, 0xC4), Ink = XColor.FromArgb(0x12, 0x31, 0x5F),
        Grey = XColor.FromArgb(0x55, 0x65, 0x7A), Line = XColor.FromArgb(0xD5, 0xE0, 0xEF);

    static ExamPdf() => GlobalFontSettings.FontResolver ??= new EmbeddedFonts();

    private static XFont F(double size, bool bold = false) => new(Font, size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);

    public static byte[] ResultSlip(AttemptReviewViewModel a)
    {
        using var doc = NewDocument("Phiếu điểm " + a.ExamTitle);
        const double left = 48, right = 547, bottom = 790;
        var page = NewPage(doc, PageOrientation.Portrait);
        var g = XGraphics.FromPdfPage(page);

        g.DrawRectangle(new XSolidBrush(Blue), 0, 0, page.Width.Point, 84);
        g.DrawString("TIN HỌC VĂN PHÒNG", F(11, true), XBrushes.White, left, 34);
        g.DrawString("PHIẾU ĐIỂM", F(22, true), XBrushes.White, left, 62);
        var y = Paragraph(g, a.ExamTitle, F(15, true), Ink, left, 104, right - left) + 10;

        void Info(string label, string value)
        {
            g.DrawString(label, F(10.5), new XSolidBrush(Grey), left, y + 9);
            y = Math.Max(y + 18, Paragraph(g, value, F(10.5, true), Ink, left + 130, y - 2, right - left - 130) + 4);
        }
        Info("Học viên", a.LearnerName);
        Info("Ngày thi", a.StartedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm"));
        Info("Thời gian làm bài", ExamDisplay.Duration(a.DurationSeconds));
        Info("Số câu đúng", $"{a.CorrectCount} / {a.TotalQuestions}");
        Info("Điểm", $"{a.Score:0.##}% (điểm đạt {a.PassScore:0.#}%)");
        Info("Kết quả", a.IsPassed ? "ĐẠT" : "KHÔNG ĐẠT");
        Info("Mã lượt thi", Code(a));
        y += 14;

        double[] x = [left, left + 40, left + 330, left + 410];
        void Head()
        {
            g.DrawRectangle(new XSolidBrush(XColor.FromArgb(0xE8, 0xF1, 0xFD)), left, y, right - left, 22);
            string[] titles = ["Câu", "Nội dung", "Mức độ", "Kết quả"];
            for (var i = 0; i < titles.Length; i++) g.DrawString(titles[i], F(9.5, true), new XSolidBrush(Ink), x[i] + 6, y + 15);
            y += 22;
        }
        Head();
        foreach (var q in a.Questions)
        {
            if (y > bottom - 24)
            {
                g.Dispose();
                g = XGraphics.FromPdfPage(NewPage(doc, PageOrientation.Portrait));
                y = 48;
                Head();
            }
            g.DrawString(q.Number.ToString(), F(9.5), new XSolidBrush(Ink), x[0] + 6, y + 14);
            g.DrawString(Fit(g, q.Content, F(9.5), x[2] - x[1] - 14), F(9.5), new XSolidBrush(Ink), x[1] + 6, y + 14);
            g.DrawString(q.Difficulty.ToDisplay(), F(9.5), new XSolidBrush(Ink), x[2] + 6, y + 14);
            g.DrawString(q.IsCorrect ? "Đúng" : q.Answered ? "Sai" : "Chưa trả lời", F(9.5, true),
                new XSolidBrush(q.IsCorrect ? XColor.FromArgb(0x0F, 0x76, 0x6E) : XColor.FromArgb(0xB4, 0x3A, 0x1E)), x[3] + 6, y + 14);
            y += 20;
            g.DrawLine(new XPen(Line, 0.6), left, y, right, y);
        }
        g.Dispose();
        return Save(doc);
    }

    public static byte[] Certificate(AttemptReviewViewModel a)
    {
        using var doc = NewDocument("Chứng nhận " + a.ExamTitle);
        var page = NewPage(doc, PageOrientation.Landscape);
        double w = page.Width.Point, h = page.Height.Point;
        using (var g = XGraphics.FromPdfPage(page))
        {
            g.DrawRectangle(new XPen(Blue, 3), 28, 28, w - 56, h - 56);
            g.DrawRectangle(new XPen(Line, 1), 38, 38, w - 76, h - 76);
            void Center(string text, double size, bool bold, XColor color, double y) =>
                g.DrawString(text, F(size, bold), new XSolidBrush(color), new XRect(60, y, w - 120, size * 1.6), XStringFormats.TopCenter);

            Center("TIN HỌC VĂN PHÒNG", 13, true, Blue, 74);
            Center("GIẤY CHỨNG NHẬN HOÀN THÀNH", 28, true, Ink, 112);
            Center("Chứng nhận học viên", 13, false, Grey, 180);
            Center(Fit(g, a.LearnerName, F(32, true), w - 140), 32, true, Blue, 206);
            Center("đã hoàn thành và đạt bài thi", 13, false, Grey, 272);
            var y = Paragraph(g, a.ExamTitle, F(18, true), Ink, 100, 300, w - 200, XParagraphAlignment.Center);
            Center($"Kết quả {a.Score:0.##}% (điểm đạt {a.PassScore:0.#}%), đúng {a.CorrectCount} / {a.TotalQuestions} câu", 13, false, Ink, y + 14);
            g.DrawLine(new XPen(Line, 1), 90, h - 104, w - 90, h - 104);
            g.DrawString("Ngày cấp: " + (a.SubmittedAt ?? a.StartedAt).ToLocalTime().ToString("dd/MM/yyyy"), F(11), new XSolidBrush(Grey), 90, h - 80);
            g.DrawString("Mã lượt thi: " + Code(a), F(11), new XSolidBrush(Grey), new XRect(90, h - 91, w - 180, 16), XStringFormats.TopRight);
        }
        return Save(doc);
    }

    private static string Code(AttemptReviewViewModel a) => $"THVP-{a.StartedAt.ToLocalTime():yyyyMMdd}-{a.AttemptId:D6}";

    private static PdfDocument NewDocument(string title)
    {
        var doc = new PdfDocument();
        doc.Info.Title = title;
        return doc;
    }

    private static PdfPage NewPage(PdfDocument doc, PageOrientation orientation)
    {
        var page = doc.AddPage();
        page.Size = PageSize.A4;
        page.Orientation = orientation;
        return page;
    }

    private static byte[] Save(PdfDocument doc)
    {
        using var stream = new MemoryStream();
        doc.Save(stream, false);
        return stream.ToArray();
    }

    /// <summary>Draws wrapped text and returns the y position below it.</summary>
    private static double Paragraph(XGraphics g, string text, XFont font, XColor color, double x, double y, double width,
        XParagraphAlignment align = XParagraphAlignment.Left)
    {
        var lines = 1;
        var current = "";
        foreach (var word in text.Split(' '))
        {
            var next = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && g.MeasureString(next, font).Width > width) { lines++; current = word; }
            else current = next;
        }
        var height = lines * font.GetHeight() + 4;
        new XTextFormatter(g) { Alignment = align }.DrawString(text, font, new XSolidBrush(color), new XRect(x, y, width, height));
        return y + height;
    }

    private static string Fit(XGraphics g, string text, XFont font, double width)
    {
        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (g.MeasureString(text, font).Width <= width) return text;
        while (text.Length > 1 && g.MeasureString(text + "…", font).Width > width) text = text[..^1];
        return text.TrimEnd() + "…";
    }

    /// <summary>Be Vietnam Pro is embedded in the app, so PDFs look the same on every server.</summary>
    private sealed class EmbeddedFonts : IFontResolver
    {
        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            new(isBold ? "BeVietnamPro-Bold.ttf" : "BeVietnamPro-Regular.ttf");

        public byte[]? GetFont(string faceName)
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Font/" + faceName)!;
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
