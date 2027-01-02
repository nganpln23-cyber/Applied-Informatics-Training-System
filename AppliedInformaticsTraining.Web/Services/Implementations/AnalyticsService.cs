using System.Globalization;
using System.Text;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Analytics;
using AppliedInformaticsTraining.Web.ViewModels.Progress;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>
/// Instructor analytics (Member 5). The filtered activity rows are aggregated in memory, which is fine for a
/// course-sized data set and keeps every formula readable (see <see cref="AnalyticsMath"/>).
/// </summary>
public class AnalyticsService(ApplicationDbContext db, IOptions<ProgressOptions> options) : IAnalyticsService
{
    private readonly ProgressOptions _opt = options.Value;

    private sealed record Row(string LearnerId, int TopicId, int? QuestionId, LearningActivitySource Source,
        bool? IsCorrect, decimal? Score, decimal? MaxScore, int? DurationSeconds, int? SourceRefId, DateTime OccurredAt);

    private async Task<List<Row>> LoadAsync(AnalyticsFilter filter, CancellationToken ct)
    {
        var (from, to) = filter.Range();
        var q = db.LearningActivities.AsNoTracking().Where(a => a.OccurredAt >= from && a.OccurredAt < to);
        if (filter.TopicId is { } topicId) q = q.Where(a => a.TopicId == topicId);
        else if (filter.ModuleId is { } moduleId) q = q.Where(a => a.Topic!.ModuleId == moduleId);
        if (filter.Source is { } source) q = q.Where(a => a.Source == source);
        if (filter.ScopeInstructorId is { } instructorId)
        {
            // An instructor sees only learners enrolled (not removed) in the classes they teach.
            var classId = filter.ClassId;
            q = q.Where(a => db.ClassEnrollments.Any(e => e.LearnerId == a.LearnerId && !e.IsDeleted
                && e.Class!.InstructorId == instructorId && (classId == null || e.ClassId == classId)));
        }

        return await q.Select(a => new Row(a.LearnerId, a.TopicId, a.QuestionId, a.Source, a.IsCorrect, a.Score,
                a.MaxScore, a.DurationSeconds, a.SourceRefId, a.OccurredAt))
            .ToListAsync(ct);
    }

    public async Task<AnalyticsViewModel> GetAnalyticsAsync(AnalyticsFilter filter, CancellationToken ct = default)
    {
        var (from, to) = filter.Range();
        var rows = await LoadAsync(filter, ct);
        var answers = rows.Where(r => r.QuestionId != null && r.IsCorrect != null).ToList();
        var practicals = rows.Where(r => r.Source == LearningActivitySource.Practical && r.MaxScore > 0).ToList();

        // ---- KPIs
        var examScores = answers.Where(r => r.Source == LearningActivitySource.Exam && r.SourceRefId != null)
            .GroupBy(r => (r.LearnerId, AttemptId: r.SourceRefId!.Value))
            .Select(g => (g.Key.AttemptId, Score: g.Count(r => r.IsCorrect == true) * 100.0 / g.Count()))
            .ToList();
        // Every exam has its own pass mark, stored with the attempt.
        var attemptIds = examScores.Select(s => s.AttemptId).ToList();
        var passed = await db.ExamAttempts.AsNoTracking().Where(a => attemptIds.Contains(a.AttemptId) && a.IsPassed != null)
            .ToDictionaryAsync(a => a.AttemptId, a => a.IsPassed!.Value, ct);
        var timed = answers.Where(r => r.DurationSeconds is > 0).ToList();

        var kpis = new AnalyticsKpis
        {
            ActiveLearners = rows.Select(r => r.LearnerId).Distinct().Count(),
            AnswersRecorded = answers.Count,
            AverageAccuracy = AnalyticsMath.Percent(answers.Count(a => a.IsCorrect == true), answers.Count),
            ExamAttempts = examScores.Count,
            ExamPassRate = examScores.Count == 0 ? null
                : AnalyticsMath.Percent(examScores.Count(s => passed.TryGetValue(s.AttemptId, out var ok) ? ok : s.Score >= _opt.ExamPassPercent), examScores.Count),
            AverageExamScore = examScores.Count == 0 ? null : Math.Round(examScores.Average(s => s.Score), 1),
            AverageSecondsPerQuestion = timed.Count == 0 ? null : Math.Round(timed.Average(r => r.DurationSeconds!.Value), 1),
            PracticalsGraded = practicals.Count,
            PracticalAverage = practicals.Count == 0 ? null
                : Math.Round(practicals.Average(p => (double)(p.Score!.Value / p.MaxScore!.Value) * 100), 1)
        };

        // ---- Topics
        var topicIds = rows.Select(r => r.TopicId).Distinct().ToList();
        var topicNames = await db.Topics.AsNoTracking()
            .Where(t => topicIds.Contains(t.TopicId))
            .Select(t => new { t.TopicId, t.Name, ModuleName = t.Module!.Name })
            .ToDictionaryAsync(t => t.TopicId, ct);
        var scopedLearners = rows.Select(r => r.LearnerId).Distinct().ToList();
        var completed = await db.LearnerTopicProgress.AsNoTracking()
            .Where(p => topicIds.Contains(p.TopicId) && p.IsCompleted && (filter.ScopeInstructorId == null || scopedLearners.Contains(p.LearnerId)))
            .GroupBy(p => p.TopicId)
            .Select(g => new { TopicId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TopicId, x => x.Count, ct);

        var topics = answers.GroupBy(a => a.TopicId)
            .Select(g =>
            {
                var t = topicNames.GetValueOrDefault(g.Key);
                var withTime = g.Where(a => a.DurationSeconds is > 0).ToList();
                return new TopicAnalyticsRow
                {
                    TopicId = g.Key,
                    TopicName = t?.Name ?? $"Topic #{g.Key}",
                    ModuleName = t?.ModuleName ?? string.Empty,
                    Learners = g.Select(a => a.LearnerId).Distinct().Count(),
                    Answers = g.Count(),
                    Accuracy = AnalyticsMath.Percent(g.Count(a => a.IsCorrect == true), g.Count()),
                    CompletedLearners = completed.GetValueOrDefault(g.Key),
                    AverageSeconds = withTime.Count == 0 ? null : Math.Round(withTime.Average(a => a.DurationSeconds!.Value), 1)
                };
            })
            .OrderBy(t => t.Accuracy)
            .ToList();

        // ---- Questions (difficulty and discrimination)
        var learnerAccuracy = answers.GroupBy(a => a.LearnerId)
            .ToDictionary(g => g.Key, g => g.Count(a => a.IsCorrect == true) / (double)g.Count());
        var (upper, lower) = AnalyticsMath.UpperLowerGroups(learnerAccuracy);

        var questionIds = answers.Select(a => a.QuestionId!.Value).Distinct().ToList();
        var questionInfo = await db.Questions.AsNoTracking()
            .Where(q => questionIds.Contains(q.QuestionId))
            .Select(q => new { q.QuestionId, q.Content, q.Difficulty, TopicName = q.Topic!.Name })
            .ToDictionaryAsync(q => q.QuestionId, ct);

        var questions = answers.GroupBy(a => a.QuestionId!.Value)
            .Select(g =>
            {
                var info = questionInfo.GetValueOrDefault(g.Key);
                var withTime = g.Where(a => a.DurationSeconds is > 0).ToList();
                return new QuestionAnalyticsRow
                {
                    QuestionId = g.Key,
                    Content = info?.Content ?? $"Question #{g.Key}",
                    TopicName = info?.TopicName ?? string.Empty,
                    Difficulty = info?.Difficulty ?? QuestionDifficulty.Medium,
                    Attempts = g.Count(),
                    DifficultyIndex = Math.Round(g.Count(a => a.IsCorrect == true) / (double)g.Count(), 2),
                    Discrimination = AnalyticsMath.Discrimination(
                        g.Select(a => (a.LearnerId, a.IsCorrect == true)), upper, lower),
                    AverageSeconds = withTime.Count == 0 ? null : Math.Round(withTime.Average(a => a.DurationSeconds!.Value), 1)
                };
            })
            .OrderBy(q => q.DifficultyIndex).ThenByDescending(q => q.Attempts)
            .ToList();

        // ---- Learners
        var learnerIds = rows.Select(r => r.LearnerId).Distinct().ToList();
        var users = await db.Users.AsNoTracking()
            .Where(u => learnerIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.UserName })
            .ToDictionaryAsync(u => u.Id, ct);
        var completedByLearner = await db.LearnerTopicProgress.AsNoTracking()
            .Where(p => learnerIds.Contains(p.LearnerId) && p.IsCompleted)
            .GroupBy(p => p.LearnerId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        var learners = rows.GroupBy(r => r.LearnerId)
            .Select(g =>
            {
                var a = g.Where(r => r.IsCorrect != null).ToList();
                var acc = AnalyticsMath.Percent(a.Count(r => r.IsCorrect == true), a.Count);
                var u = users.GetValueOrDefault(g.Key);
                return new LearnerAnalyticsRow
                {
                    LearnerId = g.Key,
                    FullName = u?.FullName ?? "(người dùng đã bị xoá)",
                    UserName = u?.UserName ?? string.Empty,
                    Answers = a.Count,
                    Accuracy = acc,
                    CompletedTopics = completedByLearner.GetValueOrDefault(g.Key),
                    LastActive = g.Max(r => r.OccurredAt),
                    AtRisk = a.Count >= _opt.MinAnswersForWeakness && acc < _opt.WeakAccuracy
                };
            })
            .OrderByDescending(l => l.AtRisk).ThenBy(l => l.Accuracy)
            .ToList();

        // ---- Heat map: the learners and the topics with the most answers, so the table stays readable
        var heatTopics = topics.OrderByDescending(t => t.Answers).Take(HeatMapTopics)
            .OrderBy(t => t.ModuleName).ThenBy(t => t.TopicName).Select(t => (t.TopicId, t.TopicName)).ToList();
        var cells = answers.GroupBy(a => a.LearnerId).ToDictionary(g => g.Key, g => g.GroupBy(a => a.TopicId)
            .ToDictionary(t => t.Key, t => AnalyticsMath.Percent(t.Count(a => a.IsCorrect == true), t.Count())));
        var heatLearners = learners.Where(l => l.Answers > 0).Take(HeatMapLearners)
            .Select(l => (l.FullName, cells[l.LearnerId])).OrderBy(l => l.FullName).ToList();

        // ---- Daily trend
        var byDay = answers.GroupBy(a => a.OccurredAt.Date).ToDictionary(g => g.Key);
        var daily = new List<DailyActivityPoint>();
        for (var d = from; d < to; d = d.AddDays(1))
        {
            byDay.TryGetValue(d, out var g);
            daily.Add(new DailyActivityPoint
            {
                Day = DateOnly.FromDateTime(d),
                Answers = g?.Count() ?? 0,
                Correct = g?.Count(a => a.IsCorrect == true) ?? 0
            });
        }

        return new AnalyticsViewModel
        {
            Filter = filter,
            FromUtc = from,
            ToUtc = to.AddDays(-1),
            Kpis = kpis,
            Topics = topics,
            Questions = questions,
            Learners = learners,
            PassRates = await GetPassRatesAsync(filter, ct),
            HeatMap = new MasteryHeatMap { Topics = heatTopics, Learners = heatLearners },
            Daily = daily,
            WeakAccuracy = _opt.WeakAccuracy,
            Modules = await db.Modules.AsNoTracking().OrderBy(m => m.Name)
                .Select(m => new SelectListItem(m.Name, m.ModuleId.ToString(), m.ModuleId == filter.ModuleId))
                .ToListAsync(ct),
            TopicOptions = await db.Topics.AsNoTracking()
                .Where(t => filter.ModuleId == null || t.ModuleId == filter.ModuleId)
                .OrderBy(t => t.Module!.Name).ThenBy(t => t.Name)
                .Select(t => new SelectListItem(t.Module!.Name + " / " + t.Name, t.TopicId.ToString(), t.TopicId == filter.TopicId))
                .ToListAsync(ct),
            ClassOptions = await db.Classes.AsNoTracking()
                .Where(c => filter.ScopeInstructorId == null || c.InstructorId == filter.ScopeInstructorId)
                .OrderByDescending(c => c.StartDate)
                .Select(c => new SelectListItem(c.Code + " – " + c.Name, c.ClassId.ToString(), c.ClassId == filter.ClassId))
                .ToListAsync(ct)
        };
    }

    private const int HeatMapTopics = 20, HeatMapLearners = 40;

    /// <summary>Attempts of the learners of each class at the exams published to that class.</summary>
    private async Task<List<ClassModulePassRow>> GetPassRatesAsync(AnalyticsFilter filter, CancellationToken ct)
    {
        var (from, to) = filter.Range();
        var rows = await (
            from e in db.ClassEnrollments.AsNoTracking()
            where !e.IsDeleted && (filter.ScopeInstructorId == null || e.Class!.InstructorId == filter.ScopeInstructorId)
                && (filter.ClassId == null || e.ClassId == filter.ClassId)
            from a in db.ExamAttempts
            where a.LearnerId == e.LearnerId && a.IsPassed != null && a.SubmittedAt >= @from && a.SubmittedAt < to
                && db.ExamClasses.Any(c => c.ExamId == a.ExamId && c.ClassId == e.ClassId)
            from m in db.Modules
            where (filter.ModuleId == null || m.ModuleId == filter.ModuleId)
                && a.Questions.Any(q => q.Question!.Topic!.ModuleId == m.ModuleId && (filter.TopicId == null || q.TopicId == filter.TopicId))
            select new { Class = e.Class!.Code + " – " + e.Class.Name, Module = m.Name, a.AttemptId, a.IsPassed }).ToListAsync(ct);
        return rows.GroupBy(r => (r.Class, r.Module))
            .Select(g => new ClassModulePassRow(g.Key.Class, g.Key.Module, g.Count(), g.Count(r => r.IsPassed == true)))
            .OrderBy(r => r.ClassName).ThenBy(r => r.ModuleName).ToList();
    }

    public async Task<(string FileName, byte[] Content)> ExportExcelAsync(AnalyticsFilter filter, CancellationToken ct = default)
    {
        var vm = await GetAnalyticsAsync(filter, ct);
        var k = vm.Kpis;
        var bytes = ExcelTables.Build(
            new("Tổng quan", ["Chỉ số", "Giá trị"],
            [
                ["Lớp", vm.ClassOptions.FirstOrDefault(c => c.Selected)?.Text ?? "Tất cả lớp của tôi"],
                ["Từ ngày", vm.FromUtc], ["Đến ngày", vm.ToUtc],
                ["Học viên hoạt động", k.ActiveLearners], ["Câu trả lời", k.AnswersRecorded], ["Độ chính xác (%)", k.AverageAccuracy],
                ["Lượt thi", k.ExamAttempts], ["Tỉ lệ đạt (%)", k.ExamPassRate], ["Điểm thi trung bình (%)", k.AverageExamScore],
                ["Giây trung bình mỗi câu", k.AverageSecondsPerQuestion], ["Bài thực hành đã chấm", k.PracticalsGraded], ["Điểm thực hành trung bình (%)", k.PracticalAverage]
            ]),
            new("Học viên", ["Họ tên", "Tên đăng nhập", "Câu trả lời", "Độ chính xác (%)", "Chủ đề đã xong", "Hoạt động gần nhất", "Cần chú ý"],
                vm.Learners.Select(l => new object?[] { l.FullName, l.UserName, l.Answers, l.Accuracy, l.CompletedTopics, l.LastActive.ToLocalTime(), l.AtRisk ? "Có" : "" })),
            new("Tỉ lệ đạt", ["Lớp", "Môn học", "Lượt thi", "Đạt", "Tỉ lệ đạt (%)"],
                vm.PassRates.Select(r => new object?[] { r.ClassName, r.ModuleName, r.Attempts, r.Passed, r.PassRate })),
            new("Chủ đề", ["Môn học", "Chủ đề", "Học viên", "Câu trả lời", "Độ chính xác (%)", "Hoàn thành", "Giây trung bình"],
                vm.Topics.Select(t => new object?[] { t.ModuleName, t.TopicName, t.Learners, t.Answers, t.Accuracy, t.CompletedLearners, t.AverageSeconds })),
            new("Học viên x chủ đề", ["Học viên", .. vm.HeatMap.Topics.Select(t => t.Name)],
                vm.HeatMap.Learners.Select(l => new object?[] { l.Name }.Concat(vm.HeatMap.Topics.Select(t => l.Accuracy.TryGetValue(t.TopicId, out var v) ? (object?)v : null)).ToArray())),
            new("Câu hỏi", ["Câu hỏi", "Chủ đề", "Mức", "Lượt trả lời", "Chỉ số độ khó p", "Độ phân biệt D", "Giây trung bình", "Cảnh báo"],
                vm.Questions.Select(q => new object?[] { q.Content, q.TopicName, q.Difficulty.ToDisplay(), q.Attempts, q.DifficultyIndex, q.Discrimination, q.AverageSeconds, q.Flag == "OK" ? "" : q.Flag })));
        return ($"bao-cao-lop-{vm.FromUtc:yyyyMMdd}-{vm.ToUtc:yyyyMMdd}.xlsx", bytes);
    }

    public async Task<(string FileName, byte[] Content)> ExportCsvAsync(AnalyticsFilter filter, string report,
        CancellationToken ct = default)
    {
        var vm = await GetAnalyticsAsync(filter, ct);
        var csv = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;
        switch (report?.ToLowerInvariant())
        {
            case "questions":
                csv.AppendLine("QuestionId,Question,Topic,Difficulty,Attempts,DifficultyIndex,Discrimination,AvgSeconds,Flag");
                foreach (var q in vm.Questions)
                    csv.AppendLine(string.Join(",", q.QuestionId, Csv(q.Content), Csv(q.TopicName), q.Difficulty, q.Attempts,
                        q.DifficultyIndex.ToString(inv), q.Discrimination?.ToString(inv) ?? "", q.AverageSeconds?.ToString(inv) ?? "", Csv(q.Flag)));
                break;
            case "learners":
                csv.AppendLine("FullName,UserName,Answers,AccuracyPercent,CompletedTopics,LastActiveUtc,AtRisk");
                foreach (var l in vm.Learners)
                    csv.AppendLine(string.Join(",", Csv(l.FullName), Csv(l.UserName), l.Answers, l.Accuracy.ToString(inv),
                        l.CompletedTopics, l.LastActive.ToString("yyyy-MM-dd HH:mm", inv), l.AtRisk ? "Yes" : "No"));
                break;
            default:
                report = "topics";
                csv.AppendLine("Module,Topic,Learners,Answers,AccuracyPercent,CompletedLearners,AvgSeconds");
                foreach (var t in vm.Topics)
                    csv.AppendLine(string.Join(",", Csv(t.ModuleName), Csv(t.TopicName), t.Learners, t.Answers,
                        t.Accuracy.ToString(inv), t.CompletedLearners, t.AverageSeconds?.ToString(inv) ?? ""));
                break;
        }

        var name = $"analytics-{report}-{vm.FromUtc:yyyyMMdd}-{vm.ToUtc:yyyyMMdd}.csv";
        // UTF-8 with BOM so Excel shows Vietnamese characters correctly.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return (name, bytes);
    }

    /// <summary>Quotes a CSV cell and neutralises spreadsheet formulas (CSV injection).</summary>
    internal static string Csv(string? value)
    {
        value ??= string.Empty;
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
        {
            value = "'" + value;
        }
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

/// <summary>Formulas used in analytics, documented for the report.</summary>
public static class AnalyticsMath
{
    public static double Percent(int part, int total) => total == 0 ? 0 : Math.Round(part * 100.0 / total, 1);

    /// <summary>Classic 27% rule: learners ranked by overall accuracy; top and bottom 27% (at least one each).</summary>
    public static (HashSet<string> Upper, HashSet<string> Lower) UpperLowerGroups(IReadOnlyDictionary<string, double> learnerScore)
    {
        if (learnerScore.Count < 4)
        {
            return ([], []);
        }
        var n = Math.Max(1, (int)Math.Round(learnerScore.Count * 0.27));
        var ordered = learnerScore.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).ToList();
        return (ordered.Take(n).ToHashSet(), ordered.TakeLast(n).ToHashSet());
    }

    /// <summary>D = p(upper) - p(lower), using each learner's answers to the question. Null when a group did not answer it.</summary>
    public static double? Discrimination(IEnumerable<(string LearnerId, bool Correct)> answers,
        HashSet<string> upper, HashSet<string> lower)
    {
        if (upper.Count == 0) return null;
        var list = answers.ToList();
        var u = list.Where(a => upper.Contains(a.LearnerId)).ToList();
        var l = list.Where(a => lower.Contains(a.LearnerId)).ToList();
        if (u.Count == 0 || l.Count == 0) return null;
        return Math.Round(u.Count(a => a.Correct) / (double)u.Count - l.Count(a => a.Correct) / (double)l.Count, 2);
    }
}
