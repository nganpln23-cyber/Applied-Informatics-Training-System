using System.IO.Compression;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Questions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class QuestionExchangeService(ApplicationDbContext db, IAuditService audit) : IQuestionExchangeService
{
    public const int MaxRows = 1000;
    private const long MaxUnpackedBytes = 50 * 1024 * 1024;
    private const int OptionCount = 6, FirstOption = 5;

    private static readonly string[] Headers =
        ["Môn học", "Chủ đề", "Nội dung câu hỏi", "Loại", "Mức độ", "A", "B", "C", "D", "E", "F", "Đáp án đúng", "Giải thích", "Xuất bản"];

    public async Task<byte[]> ExportAsync(QuestionFilterVm filter, string? ownerId, CancellationToken ct = default)
    {
        var questions = await QuestionBankService.Filter(db, filter, ownerId).AsSplitQuery()
            .OrderBy(q => q.Topic!.Module!.Name).ThenBy(q => q.Topic!.Name).ThenBy(q => q.QuestionId).ToListAsync(ct);
        return ExcelTables.Build(new ExcelTables.Sheet("Câu hỏi", Headers, questions.Select(Row)));
    }

    private static object?[] Row(Question q)
    {
        var options = q.AnswerOptions.OrderBy(o => o.DisplayOrder).ToList();
        var row = new object?[Headers.Length];
        (row[0], row[1], row[2], row[3], row[4]) = (q.Topic!.Module!.Name, q.Topic.Name, q.Content, q.QuestionType.ToDisplay(), q.Difficulty.ToDisplay());
        for (var i = 0; i < Math.Min(OptionCount, options.Count); i++) row[FirstOption + i] = options[i].Content;
        row[11] = string.Join(", ", options.Take(OptionCount).Select((o, i) => (o, Letter: (char)('A' + i))).Where(x => x.o.IsCorrect).Select(x => x.Letter));
        (row[12], row[13]) = (q.Explanation, q.IsPublished ? "Có" : "Không");
        return row;
    }

    public async Task<byte[]> TemplateAsync(CancellationToken ct = default)
    {
        var topics = await db.Topics.AsNoTracking().OrderBy(t => t.Module!.Name).ThenBy(t => t.Name)
            .Select(t => new { Module = t.Module!.Name, t.Name }).ToListAsync(ct);
        var (module, topic) = topics.Count > 0 ? (topics[0].Module, topics[0].Name) : ("", "");
        using var book = new XLWorkbook();
        var ws = ExcelTables.Add(book, new("Câu hỏi", Headers,
        [
            [module, topic, "Phím tắt nào dùng để lưu tài liệu?", "Một đáp án", "Dễ", "Ctrl + S", "Ctrl + P", "Ctrl + O", "Ctrl + N", null, null, "A", "Ctrl + S gọi lệnh Save.", "Không"],
            [module, topic, "Những định dạng nào là định dạng chữ?", "Nhiều đáp án", "Trung bình", "In đậm", "In nghiêng", "Lề trang", "Khổ giấy", null, null, "A, B", "Lề trang và khổ giấy là định dạng trang.", "Không"]
        ]));
        ws.Range(2, 4, MaxRows + 1, 4).CreateDataValidation().List("\"Một đáp án,Nhiều đáp án\"");
        ws.Range(2, 5, MaxRows + 1, 5).CreateDataValidation().List("\"Dễ,Trung bình,Khó\"");
        ws.Range(2, 14, MaxRows + 1, 14).CreateDataValidation().List("\"Có,Không\"");
        ExcelTables.Add(book, new("Danh sách chủ đề", ["Môn học", "Chủ đề"], topics.Select(t => new object?[] { t.Module, t.Name })));
        return ExcelTables.ToBytes(book);
    }

    public async Task<QuestionImportResult> ImportAsync(Stream file, string userId, CancellationToken ct = default)
    {
        var result = new QuestionImportResult();
        var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        XLWorkbook book;
        try
        {
            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Read, leaveOpen: true))
            {
                if (zip.Entries.Sum(e => e.Length) > MaxUnpackedBytes) throw new InvalidDataException("too large");
            }
            buffer.Position = 0;
            book = new XLWorkbook(buffer);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            result.Errors.Add(new(0, "Không đọc được file. Hãy dùng file .xlsx tạo từ file mẫu."));
            return result;
        }

        using (book)
        {
            var ws = book.Worksheets.First();
            for (var c = 0; c < Headers.Length; c++)
            {
                if (!Same(Text(ws, 1, c), Headers[c]))
                {
                    result.Errors.Add(new(1, $"Cột {c + 1} phải là \"{Headers[c]}\". Hãy giữ nguyên dòng tiêu đề của file mẫu."));
                    return result;
                }
            }
            var last = ws.LastRowUsed()?.RowNumber() ?? 1;
            var rows = Enumerable.Range(2, Math.Max(0, last - 1)).Where(r => Enumerable.Range(0, Headers.Length).Any(c => Text(ws, r, c).Length > 0)).ToList();
            if (rows.Count == 0 || rows.Count > MaxRows)
            {
                result.Errors.Add(new(0, rows.Count == 0 ? "File không có câu hỏi nào." : $"Mỗi lần nhập tối đa {MaxRows} câu hỏi, file này có {rows.Count}."));
                return result;
            }

            var topics = await db.Topics.AsNoTracking().Select(t => new { t.TopicId, t.Name, Module = t.Module!.Name }).ToListAsync(ct);
            var known = (await db.Questions.AsNoTracking().Select(q => new { q.TopicId, q.Content }).ToListAsync(ct))
                .Select(q => (q.TopicId, Key(q.Content))).ToHashSet();
            var added = new List<Question>();
            foreach (var r in rows)
            {
                var topic = topics.FirstOrDefault(t => Same(t.Module, Text(ws, r, 0)) && Same(t.Name, Text(ws, r, 1)));
                if (topic is null)
                {
                    result.Errors.Add(new(r, $"Không có chủ đề \"{Text(ws, r, 1)}\" trong môn \"{Text(ws, r, 0)}\"."));
                    continue;
                }
                var (question, error) = Read(ws, r, topic.TopicId, userId);
                if (question is null) result.Errors.Add(new(r, error!));
                else if (!known.Add((topic.TopicId, Key(question.Content)))) result.Skipped++;
                else added.Add(question);
            }
            if (result.Errors.Count > 0) return result;

            db.Questions.AddRange(added);
            await db.SaveChangesAsync(ct);
            result.Added = added.Count;
            await audit.LogAsync("Question.Import", null, $"{result.Added} added, {result.Skipped} skipped");
            return result;
        }
    }

    private static (Question? Question, string? Error) Read(IXLWorksheet ws, int row, int topicId, string userId)
    {
        string T(int c) => Text(ws, row, c);
        if (T(2).Length is < 5 or > 2000) return (null, "Nội dung câu hỏi phải từ 5 đến 2000 ký tự.");
        if (T(12).Length > 2000) return (null, "Giải thích dài tối đa 2000 ký tự.");
        if (Parse<QuestionType>(T(3)) is not { } type) return (null, "Loại phải là \"Một đáp án\" hoặc \"Nhiều đáp án\".");
        if (Parse<QuestionDifficulty>(T(4)) is not { } difficulty) return (null, "Mức độ phải là \"Dễ\", \"Trung bình\" hoặc \"Khó\".");

        var correct = T(11).ToUpperInvariant().Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var options = Enumerable.Range(0, OptionCount).Select(i => (Letter: ((char)('A' + i)).ToString(), Text: T(FirstOption + i))).Where(o => o.Text.Length > 0)
            .Select(o => (o.Letter, Option: new AnswerOptionInputVm { Content = o.Text, IsCorrect = correct.Contains(o.Letter) })).ToList();
        if (correct.FirstOrDefault(c => options.All(o => o.Letter != c)) is { } unknown) return (null, $"Đáp án đúng \"{unknown}\" không có nội dung ở cột tương ứng.");
        if (options.Any(o => o.Option.Content.Length > 1000)) return (null, "Mỗi đáp án dài tối đa 1000 ký tự.");
        var publish = Same(T(13), "Có");
        if (!publish && T(13).Length > 0 && !Same(T(13), "Không")) return (null, "Cột Xuất bản phải là \"Có\" hoặc \"Không\".");
        if (QuestionBankService.ValidateOptions(type, options.Select(o => o.Option).ToList(), publish) is { } error) return (null, error);

        return (new Question
        {
            TopicId = topicId, Content = T(2), QuestionType = type, Difficulty = difficulty, Explanation = T(12).Length == 0 ? null : T(12),
            IsPublished = publish, CreatedById = userId, CreatedAt = DateTime.UtcNow,
            AnswerOptions = options.Select((o, i) => new AnswerOption { Content = o.Option.Content, IsCorrect = o.Option.IsCorrect, DisplayOrder = i + 1 }).ToList()
        }, null);
    }

    /// <summary>The stored value of a cell. Formulas are not calculated.</summary>
    private static string Text(IXLWorksheet ws, int row, int column)
    {
        var cell = ws.Cell(row, column + 1);
        return (cell.HasFormula ? cell.CachedValue.ToString() : cell.GetString()).Trim();
    }

    private static string Key(string s) => string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    private static bool Same(string a, string b) => Key(a.Normalize()) == Key(b.Normalize());
    private static T? Parse<T>(string text) where T : struct, Enum =>
        Enum.GetValues<T>().Cast<T?>().FirstOrDefault(v => Same(v!.Value.ToDisplay(), text));
}
