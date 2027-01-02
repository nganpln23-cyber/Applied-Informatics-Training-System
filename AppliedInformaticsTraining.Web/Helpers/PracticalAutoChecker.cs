using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.OfficeExams;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Countdown of an exercise with a time limit, computed on the server.</summary>
public record PracticalTimer(int Minutes, bool Started, int RemainingSeconds, bool Expired)
{
    public static readonly PracticalTimer None = new(0, false, 0, false);
    public bool HasLimit => Minutes > 0;
}

/// <summary>Runs every automatic check of an exercise on a submission: Excel cells (ExcelChecker) and file rules (OfficeRules).</summary>
public static class PracticalAutoChecker
{
    public static (IReadOnlyList<AutoCheckResult> Results, string? Error) Check(PracticalExercise exercise, PracticalSubmission submission, string privateRoot)
    {
        var cells = exercise.Checklists.Where(c => c.CheckCell != null).ToList();
        var rules = exercise.Checklists.Where(c => c.CheckRule != null).ToList();
        if (cells.Count == 0 && rules.Count == 0) return ([], null);

        var path = FileUploadHelper.ResolvePath(submission.FilePath, privateRoot);
        if (path != null && !File.Exists(path)) path = null;
        var results = new List<AutoCheckResult>();
        string? error = null;

        if (cells.Count > 0)
        {
            var isXlsx = path?.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) == true;
            using var wb = submission.SheetContent != null ? ExcelChecker.FromSheet(submission.SheetContent) : isXlsx ? ExcelChecker.FromFile(path!) : null;
            if (wb != null) results.AddRange(ExcelChecker.Check(wb, cells));
            else error = submission.FilePath?.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) == true
                ? "Không đọc được tệp .xlsx của học viên để tự kiểm tra."
                : "Bài nộp không có bảng tính hay tệp .xlsx nên không tự kiểm tra được.";
        }
        if (rules.Count > 0)
        {
            var (checkedRules, ruleError) = OfficeRules.Check(path, exercise.OfficeApp, rules);
            results.AddRange(checkedRules);
            error ??= ruleError;
        }
        var order = exercise.Checklists.ToDictionary(c => c.Id, c => c.OrderIndex);
        return (results.OrderBy(r => order[r.ChecklistId]).ToList(), error);
    }
}
