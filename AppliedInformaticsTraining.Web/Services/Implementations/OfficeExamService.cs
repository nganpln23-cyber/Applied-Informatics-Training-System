using System.Text.Json;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.OfficeExams;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.OfficeExams;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class OfficeExamService(
    ApplicationDbContext db,
    IClassAccessService access,
    IWebHostEnvironment env,
    TimeProvider clock,
    ILogger<OfficeExamService> logger) : IOfficeExamService
{
    /// <summary>An upload started in the last seconds may arrive a little after the deadline.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(30);

    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private string Root => FileUploadHelper.PrivateRoot(env);

    public async Task<IReadOnlyList<OfficeExamCard>> GetCardsAsync(string learnerId, CancellationToken ct = default)
    {
        await SubmitExpiredAsync(learnerId, ct);
        var enrolled = (await AppsAsync(access.EnrolledClassIds(learnerId), ct)).Keys;
        var writable = (await AppsAsync(access.WritableClassIds(learnerId), ct)).Keys;
        var attempts = await db.OfficeExamAttempts.AsNoTracking().Where(a => a.LearnerId == learnerId).OrderByDescending(a => a.StartedAt).ToListAsync(ct);
        return OfficeExamCatalog.All.Where(e => enrolled.Contains(e.App) || attempts.Any(a => a.ExamKey == e.Key))
            .Select(e => new OfficeExamCard(e, writable.Contains(e.App),
                attempts.FirstOrDefault(a => a.ExamKey == e.Key && a.SubmittedAt == null),
                attempts.Where(a => a.ExamKey == e.Key && a.SubmittedAt != null).ToList()))
            .ToList();
    }

    public async Task<(OperationResult Result, int AttemptId)> StartAsync(string examKey, string learnerId, CancellationToken ct = default)
    {
        if (OfficeExamCatalog.Find(examKey) is not { } exam) return (OperationResult.Fail("Không tìm thấy đề thi."), 0);
        await SubmitExpiredAsync(learnerId, ct);

        var running = db.OfficeExamAttempts.Where(a => a.LearnerId == learnerId && a.ExamKey == examKey && a.SubmittedAt == null).Select(a => a.Id);
        if (await running.FirstOrDefaultAsync(ct) is > 0 and var existing) return (OperationResult.Ok(), existing);

        if (!(await AppsAsync(access.WritableClassIds(learnerId), ct)).ContainsKey(exam.App))
            return (OperationResult.Fail("Bạn cần thuộc một lớp đang mở của môn này để thi."), 0);

        var attempt = new OfficeExamAttempt
        {
            ExamKey = exam.Key, LearnerId = learnerId, StartedAt = Now, DeadlineAt = Now.AddMinutes(OfficeExam.DurationMinutes), TotalTasks = exam.TaskCount
        };
        db.OfficeExamAttempts.Add(attempt);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two clicks at the same moment: the unique index kept the other attempt.
            db.Entry(attempt).State = EntityState.Detached;
            var other = await running.FirstOrDefaultAsync(ct);
            return other > 0 ? (OperationResult.Ok(), other) : (OperationResult.Fail("Chưa bắt đầu được bài thi. Hãy thử lại."), 0);
        }
        return (OperationResult.Ok(), attempt.Id);
    }

    public async Task<(OfficeExamTake? Take, bool IsFinished)?> GetTakeAsync(int attemptId, string learnerId, CancellationToken ct = default)
    {
        var attempt = await OwnAsync(attemptId, learnerId, ct);
        if (attempt is null) return null;
        if (attempt.SubmittedAt != null) return (null, true);
        if (Now >= attempt.DeadlineAt || OfficeExamCatalog.Find(attempt.ExamKey) is not { } exam)
        {
            await GradeAsync(attempt, true, ct);
            return (null, true);
        }
        return (new OfficeExamTake(exam, attempt.Id, (int)Math.Ceiling((attempt.DeadlineAt - Now).TotalSeconds), attempt.Files.ToDictionary(f => f.ProjectNumber)), false);
    }

    public async Task<OperationResult> UploadAsync(int attemptId, int projectNumber, IFormFile? file, string learnerId, CancellationToken ct = default)
    {
        var attempt = await OwnAsync(attemptId, learnerId, ct);
        if (attempt is null || OfficeExamCatalog.Find(attempt.ExamKey) is not { } exam || projectNumber < 1 || projectNumber > exam.Projects.Count)
            return OperationResult.Fail("Không tìm thấy bài thi.");
        if (attempt.SubmittedAt != null || Now > attempt.DeadlineAt + Grace) return OperationResult.Fail("Bài thi đã kết thúc nên không nhận thêm tệp.");

        var project = exam.Projects[projectNumber - 1];
        var extension = Path.GetExtension(project.File);
        if (file is { Length: > 0 } && Path.GetExtension(file.FileName).Equals(extension, StringComparison.OrdinalIgnoreCase))
        {
            // Only says whether it is the file of this project: what is right or wrong is shown after the exam.
            try
            {
                using var stream = file.OpenReadStream();
                var opened = OfficeExamCatalog.Open(exam.App, stream);
                if (!opened.Mentions(project.Anchor))
                    return OperationResult.Fail($"Tệp này không phải tệp của dự án {projectNumber}. Hãy kiểm tra lại tên tệp vừa chọn.");
            }
            catch (InvalidDataException)
            {
                return OperationResult.Fail("Không đọc được tệp. Hãy lưu lại trong Office (không đặt mật khẩu) rồi tải lên.");
            }
        }

        var saved = await FileUploadHelper.SaveFileAsync(file, "office-exams", Root, [extension]);
        if (!saved.IsSuccess) return OperationResult.Fail(saved.ErrorMessage);

        var row = attempt.Files.FirstOrDefault(f => f.ProjectNumber == projectNumber);
        var old = row?.FilePath;
        if (row is null) attempt.Files.Add(row = new OfficeExamFile { ProjectNumber = projectNumber });
        (row.FilePath, row.OriginalFileName, row.UploadedAt) = (saved.FilePath, saved.OriginalFileName, Now);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            FileUploadHelper.DeleteFile(saved.FilePath, Root);
            return OperationResult.Fail("Tệp của dự án này đang được lưu. Hãy tải lại trang.");
        }
        FileUploadHelper.DeleteFile(old, Root);
        return OperationResult.Ok();
    }

    public async Task<bool> SubmitAsync(int attemptId, string learnerId, CancellationToken ct = default)
    {
        var attempt = await OwnAsync(attemptId, learnerId, ct);
        if (attempt is null) return false;
        if (attempt.SubmittedAt == null) await GradeAsync(attempt, Now >= attempt.DeadlineAt, ct);
        return true;
    }

    public Task<int> SubmitExpiredAsync(CancellationToken ct = default) => SubmitExpiredAsync(null, ct);

    private async Task<int> SubmitExpiredAsync(string? learnerId, CancellationToken ct)
    {
        var limit = Now - Grace;
        var expired = await db.OfficeExamAttempts.Include(a => a.Files)
            .Where(a => a.SubmittedAt == null && a.DeadlineAt < limit && (learnerId == null || a.LearnerId == learnerId))
            .OrderBy(a => a.DeadlineAt).Take(20).ToListAsync(ct);
        foreach (var attempt in expired) await GradeAsync(attempt, true, ct);
        return expired.Count;
    }

    /// <summary>Marks the uploaded files. A project without a file scores nothing. Only the first call of two at the same time is kept.</summary>
    private async Task GradeAsync(OfficeExamAttempt attempt, bool auto, CancellationToken ct)
    {
        var exam = OfficeExamCatalog.Find(attempt.ExamKey);
        var projects = new List<OfficeProjectMark>();
        foreach (var (project, number) in (exam?.Projects ?? []).Select((p, i) => (p, i + 1)))
        {
            var file = attempt.Files.FirstOrDefault(f => f.ProjectNumber == number);
            var opened = file is null ? null : OpenStored(exam!.App, file);
            projects.Add(new OfficeProjectMark(project.Title, file != null,
                project.Tasks.Select(t => new OfficeTaskMark(t.Text, t.HowTo, t.Skill, OfficeExamCatalog.Passes(t, opened))).ToList()));
        }

        var done = projects.Sum(p => p.Tasks.Count(t => t.Done));
        var total = projects.Sum(p => p.Tasks.Count);
        var json = JsonSerializer.Serialize(new OfficeExamMarks(exam?.Skills.ToList() ?? [], projects));
        var at = Now > attempt.DeadlineAt ? attempt.DeadlineAt : Now;
        await db.OfficeExamAttempts.Where(a => a.Id == attempt.Id && a.SubmittedAt == null).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.SubmittedAt, at).SetProperty(a => a.IsAutoSubmitted, auto)
            .SetProperty(a => a.CorrectTasks, done).SetProperty(a => a.TotalTasks, total)
            .SetProperty(a => a.Score, OfficeExam.ScoreOf(done, total)).SetProperty(a => a.ResultJson, json), ct);
        db.Entry(attempt).State = EntityState.Detached;
    }

    private OfficePackage? OpenStored(OfficeApp app, OfficeExamFile file)
    {
        try
        {
            var path = FileUploadHelper.ResolvePath(file.FilePath, Root);
            if (path is null || !File.Exists(path)) return null;
            using var stream = File.OpenRead(path);
            return OfficeExamCatalog.Open(app, stream);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            logger.LogWarning(ex, "Office exam file {FileId} could not be read.", file.Id);
            return null;
        }
    }

    public async Task<OfficeExamResult?> GetResultAsync(int attemptId, OfficeExamViewer viewer, CancellationToken ct = default)
    {
        var attempt = await (await VisibleAsync(viewer, ct)).Include(a => a.Files).Include(a => a.Learner)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.SubmittedAt != null, ct);
        if (attempt is null) return null;
        var marks = JsonSerializer.Deserialize<OfficeExamMarks>(attempt.ResultJson ?? "null") ?? new OfficeExamMarks([], []);
        var exam = OfficeExamCatalog.Find(attempt.ExamKey);
        return new OfficeExamResult(attempt, exam?.Title ?? attempt.ExamKey, exam?.App ?? OfficeApp.Word, attempt.Learner!.FullName, marks, attempt.Files.ToDictionary(f => f.ProjectNumber));
    }

    public async Task<OfficeExamResults> SearchAsync(OfficeExamViewer viewer, string? search, string? examKey, int page, CancellationToken ct = default)
    {
        var query = await VisibleAsync(viewer, ct);
        if (OfficeExamCatalog.Find(examKey) != null) query = query.Where(a => a.ExamKey == examKey);
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search)) query = query.Where(a => a.Learner!.FullName.Contains(search) || a.Learner.UserName!.Contains(search));
        var rows = query.OrderByDescending(a => a.StartedAt).ThenByDescending(a => a.Id)
            .Select(a => new OfficeExamRow(a.Id, a.ExamKey, a.Learner!.FullName, a.Learner.UserName!, a.StartedAt, a.SubmittedAt, a.IsAutoSubmitted, a.Score, a.CorrectTasks, a.TotalTasks));
        return new OfficeExamResults(await PaginatedList<OfficeExamRow>.CreateAsync(rows, page, 20), search, examKey);
    }

    private Task<OfficeExamAttempt?> OwnAsync(int id, string learnerId, CancellationToken ct) =>
        db.OfficeExamAttempts.Include(a => a.Files).FirstOrDefaultAsync(a => a.Id == id && a.LearnerId == learnerId, ct);

    /// <summary>Learners see their own attempts; instructors those of the learners of their classes, for the application the class teaches.</summary>
    private async Task<IQueryable<OfficeExamAttempt>> VisibleAsync(OfficeExamViewer viewer, CancellationToken ct)
    {
        var all = db.OfficeExamAttempts.AsNoTracking();
        if (viewer.Role == OfficeExamRole.Admin) return all;
        if (viewer.Role == OfficeExamRole.Learner) return all.Where(a => a.LearnerId == viewer.UserId);

        var classes = await AppsAsync(access.InstructorClassIds(viewer.UserId), ct);
        int[] Of(OfficeApp app) => classes.GetValueOrDefault(app, []);
        string[] Keys(OfficeApp app) => OfficeExamCatalog.All.Where(e => e.App == app).Select(e => e.Key).ToArray();
        var (word, excel, ppt) = (Of(OfficeApp.Word), Of(OfficeApp.Excel), Of(OfficeApp.PowerPoint));
        var (wordKeys, excelKeys, pptKeys) = (Keys(OfficeApp.Word), Keys(OfficeApp.Excel), Keys(OfficeApp.PowerPoint));
        var learners = db.ClassEnrollments.Where(e => !e.IsDeleted);
        return all.Where(a =>
            (wordKeys.Contains(a.ExamKey) && learners.Any(e => e.LearnerId == a.LearnerId && word.Contains(e.ClassId))) ||
            (excelKeys.Contains(a.ExamKey) && learners.Any(e => e.LearnerId == a.LearnerId && excel.Contains(e.ClassId))) ||
            (pptKeys.Contains(a.ExamKey) && learners.Any(e => e.LearnerId == a.LearnerId && ppt.Contains(e.ClassId))));
    }

    /// <summary>
    /// Office applications taught in these classes, with the classes of each one. The name of the module decides
    /// ("Microsoft Word"); a general module ("Tin học văn phòng") counts for every application named by its topics.
    /// </summary>
    private async Task<Dictionary<OfficeApp, int[]>> AppsAsync(IQueryable<int> classIds, CancellationToken ct)
    {
        var classes = await db.Classes.AsNoTracking().Where(c => classIds.Contains(c.ClassId))
            .Select(c => new { c.ClassId, c.Module!.Name, Topics = c.Module.Topics.Select(t => t.Name).ToList() }).ToListAsync(ct);
        return classes.SelectMany(c => (StudyArt.App(c.Name) is { } app ? [app] : c.Topics.Select(t => StudyArt.App(t)).OfType<OfficeApp>().Distinct())
                .Select(a => (App: a, c.ClassId)))
            .GroupBy(c => c.App, c => c.ClassId).ToDictionary(g => g.Key, g => g.ToArray());
    }
}
