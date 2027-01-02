using System.Security.Claims;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Controllers
{
    /// <summary>
    /// Learner side of practical exercises (Member 4).
    /// Integration fixes: learner-only access, no anonymous "test-learner" fallback, Office-only uploads,
    /// submissions and sample solutions served through authorized actions instead of public URLs.
    /// </summary>
    [Authorize(Roles = AppRoles.Learner)]
    public class PracticalTaskController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly Services.Interfaces.IPracticalAccessService _access;
        private readonly TimeProvider _clock;

        public PracticalTaskController(ApplicationDbContext context, IWebHostEnvironment env,
            Services.Interfaces.IPracticalAccessService access, TimeProvider clock)
        {
            _clock = clock;
            _access = access;
            _context = context;
            _env = env;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        /// <summary>Exercises whose topic and module are active.</summary>
        private IQueryable<PracticalExercise> Available() =>
            _context.PracticalExercises.Where(e => e.Topic != null && e.Topic.IsActive && e.Topic.Module!.IsActive);

        // GET: /PracticalTask  (practice sets assigned to the learner's classes)
        public async Task<IActionResult> Index() => View(await _access.GetLearnerAssignmentsAsync(UserId));

        // GET: /PracticalTask/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var exercise = await Available()
                .Include(e => e.Topic)
                .Include(e => e.Checklists.OrderBy(c => c.OrderIndex))
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();

            // Only exercises of practice sets assigned to one of the learner's classes (and already open).
            var access = await _access.GetExerciseAccessAsync(id, UserId);
            if (!access.CanView) return NotFound();
            ViewBag.Access = access;

            var userId = UserId;
            var submission = await _context.PracticalSubmissions
                .Include(s => s.ChecklistScores)
                    .ThenInclude(cs => cs.GradingChecklist)
                .FirstOrDefaultAsync(s => s.PracticalExerciseId == id && s.LearnerId == userId);

            ViewBag.Submission = submission;
            ViewBag.Timer = await GetTimerAsync(exercise);
            if (submission != null) ViewBag.AutoChecks = PracticalAutoChecker.Check(exercise, submission, FileUploadHelper.PrivateRoot(_env)).Results;
            if (exercise.OfficeApp == OfficeApp.Excel)
            {
                ViewBag.SheetStart = submission?.SheetContent ?? exercise.SheetTemplate ?? TemplateFromStarter(exercise);
                ViewBag.HasAutoCheck = exercise.Checklists.Any(c => c.CheckCell != null);
            }
            return View(exercise);
        }

        /// <summary>Extra time for the upload itself when the countdown reaches zero.</summary>
        private static readonly TimeSpan UploadGrace = TimeSpan.FromMinutes(1);

        /// <summary>Time limit of an exercise for the current learner. The start is stored on the server, so reloading does not reset it.</summary>
        private async Task<PracticalTimer> GetTimerAsync(PracticalExercise exercise)
        {
            if (exercise.TimeLimitMinutes is not { } minutes) return PracticalTimer.None;
            var userId = UserId;
            var startedAt = await _context.PracticalStarts.AsNoTracking()
                .Where(s => s.PracticalExerciseId == exercise.Id && s.LearnerId == userId).Select(s => (DateTime?)s.StartedAt).FirstOrDefaultAsync();
            if (startedAt is null) return new PracticalTimer(minutes, false, 0, false);
            var left = startedAt.Value.AddMinutes(minutes) - _clock.GetUtcNow().UtcDateTime;
            return new PracticalTimer(minutes, true, (int)Math.Max(0, Math.Ceiling(left.TotalSeconds)), left + UploadGrace < TimeSpan.Zero);
        }

        // POST: /PracticalTask/Start/5  (starts the countdown of an exercise with a time limit)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int id)
        {
            var exercise = await Available().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            var access = await _access.GetExerciseAccessAsync(id, UserId);
            if (exercise == null || !access.CanView) return NotFound();
            if (!access.CanSubmit) TempData["Error"] = access.SubmitBlockedReason;
            else if (await GetTimerAsync(exercise) is { HasLimit: true, Started: false })
            {
                _context.PracticalStarts.Add(new PracticalStart { PracticalExerciseId = id, LearnerId = UserId, StartedAt = _clock.GetUtcNow().UtcDateTime });
                try { await _context.SaveChangesAsync(); }
                catch (DbUpdateException) { /* pressed twice: the unique index kept the first start */ }
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /PracticalTask/Submit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int practicalExerciseId, IFormFile? submissionFile, string? onlineContent,
            string? sheetContent, bool removeFile = false)
        {
            var exercise = await Available().FirstOrDefaultAsync(e => e.Id == practicalExerciseId);
            if (exercise == null) return NotFound();

            var access = await _access.GetExerciseAccessAsync(practicalExerciseId, UserId);
            if (!access.CanView) return NotFound();
            if (!access.CanSubmit)
            {
                TempData["Error"] = access.SubmitBlockedReason;
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            var timer = await GetTimerAsync(exercise);
            if (timer.HasLimit && (!timer.Started || timer.Expired))
            {
                TempData["Error"] = timer.Started ? $"Đã hết {timer.Minutes} phút làm bài nên không thể nộp." : "Hãy bấm \"Bắt đầu làm bài\" trước khi nộp.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            var online = OnlineAnswerHelper.Validate(onlineContent);
            if (!online.Ok)
            {
                TempData["Error"] = online.Error;
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }
            var sheet = ExcelChecker.ValidateSheet(exercise.OfficeApp == OfficeApp.Excel ? sheetContent : null);
            if (!sheet.Ok)
            {
                TempData["Error"] = sheet.Error;
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }
            var hasFile = submissionFile is { Length: > 0 };

            var userId = UserId;
            var existingSubmission = await _context.PracticalSubmissions
                .FirstOrDefaultAsync(s => s.PracticalExerciseId == practicalExerciseId && s.LearnerId == userId);

            if (existingSubmission != null && existingSubmission.Status == SubmissionStatus.Graded)
            {
                TempData["Error"] = "Bài nộp đã được chấm nên không thể nộp lại.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            // The file is kept on resubmission unless a new one is uploaded or the learner removes it.
            var keepsOldFile = existingSubmission?.FilePath != null && !hasFile && !removeFile;
            if (!hasFile && !keepsOldFile && online.Json == null && sheet.Json == null)
            {
                TempData["Error"] = $"Hãy tải lên tệp bài làm ({string.Join(", ", FileUploadHelper.SubmissionExtensionsFor(exercise.OfficeApp))}), làm bảng tính hoặc viết bài làm trực tuyến trước khi nộp.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            var privateRoot = FileUploadHelper.PrivateRoot(_env);
            (bool IsSuccess, string ErrorMessage, string? FilePath, string? OriginalFileName) upload =
                keepsOldFile ? (true, "", existingSubmission!.FilePath, existingSubmission.OriginalFileName) : (true, "", null, null);
            if (hasFile)
            {
                upload = await FileUploadHelper.SaveFileAsync(submissionFile, "submissions", privateRoot,
                    FileUploadHelper.SubmissionExtensionsFor(exercise.OfficeApp));
                if (!upload.IsSuccess)
                {
                    TempData["Error"] = upload.ErrorMessage;
                    return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
                }
            }

            string? oldFile = null;
            if (existingSubmission == null)
            {
                _context.PracticalSubmissions.Add(new PracticalSubmission
                {
                    PracticalExerciseId = practicalExerciseId,
                    LearnerId = userId,
                    FilePath = upload.FilePath,
                    OriginalFileName = upload.OriginalFileName,
                    OnlineContent = online.Json,
                    OnlineTextLength = online.TextLength,
                    SheetContent = sheet.Json,
                    SubmittedAt = _clock.GetUtcNow().UtcDateTime,
                    Status = SubmissionStatus.Submitted
                });
            }
            else
            {
                if (!keepsOldFile) oldFile = existingSubmission.FilePath;
                existingSubmission.FilePath = upload.FilePath;
                existingSubmission.OriginalFileName = upload.OriginalFileName;
                existingSubmission.OnlineContent = online.Json;
                existingSubmission.OnlineTextLength = online.TextLength;
                existingSubmission.SheetContent = sheet.Json;
                existingSubmission.SubmittedAt = _clock.GetUtcNow().UtcDateTime;
                existingSubmission.Status = SubmissionStatus.Submitted;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Two uploads at the same moment: the unique index (exercise, learner) keeps only one.
                if (hasFile) FileUploadHelper.DeleteFile(upload.FilePath, privateRoot);
                TempData["Error"] = "Bài nộp đang được lưu. Vui lòng tải lại trang.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            FileUploadHelper.DeleteFile(oldFile, privateRoot);
            TempData["Success"] = "Đã nộp bài thực hành!";
            return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
        }

        // GET: /PracticalTask/MyFile/5  (the learner's own submitted file for exercise 5)
        public async Task<IActionResult> MyFile(int id)
        {
            var userId = UserId;
            var submission = await _context.PracticalSubmissions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.PracticalExerciseId == id && s.LearnerId == userId);
            return submission?.FilePath == null ? NotFound() : SendPrivateFile(submission.FilePath, submission.OriginalFileName ?? "bai-lam");
        }

        // GET: /PracticalTask/MySheet/5  (the learner's own online spreadsheet as .xlsx)
        public async Task<IActionResult> MySheet(int id)
        {
            var userId = UserId;
            var sheet = await _context.PracticalSubmissions.AsNoTracking()
                .Where(s => s.PracticalExerciseId == id && s.LearnerId == userId).Select(s => s.SheetContent).FirstOrDefaultAsync();
            return sheet == null ? NotFound()
                : File(ExcelChecker.ToXlsx(sheet), FileUploadHelper.ContentType("a.xlsx"), $"bai-lam-{id}.xlsx");
        }

        public record SheetCheckRequest(int ExerciseId, string? Sheet);

        // POST: /PracticalTask/CheckSheet  (JSON; automatic check of the online spreadsheet before submitting)
        // Only pass / fail and a hint are returned: the expected formulas and values stay on the server.
        [HttpPost]
        public async Task<IActionResult> CheckSheet([FromBody] SheetCheckRequest? request)
        {
            if (request == null) return BadRequest();
            var access = await _access.GetExerciseAccessAsync(request.ExerciseId, UserId);
            if (!access.CanView) return NotFound();

            var exercise = await Available().AsNoTracking().Include(e => e.Checklists)
                .FirstOrDefaultAsync(e => e.Id == request.ExerciseId && e.OfficeApp == OfficeApp.Excel);
            if (exercise == null) return NotFound();

            var sheet = ExcelChecker.ValidateSheet(request.Sheet);
            if (!sheet.Ok) return Json(new { ok = false, message = sheet.Error });
            if (sheet.Json == null) return Json(new { ok = false, message = "Bảng tính đang trống." });

            using var wb = ExcelChecker.FromSheet(sheet.Json);
            var results = ExcelChecker.Check(wb, exercise.Checklists)
                .Select(r => new { criterion = r.Criterion, passed = r.Passed, message = r.Message });
            return Json(new { ok = true, results });
        }

        /// <summary>Online spreadsheet start from the exercise's .xlsx starter file (first worksheet), when there is one.</summary>
        private string? TemplateFromStarter(PracticalExercise exercise)
        {
            if (exercise.StarterFilePath == null || !exercise.StarterFilePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)) return null;
            var path = FileUploadHelper.ResolvePath(exercise.StarterFilePath, FileUploadHelper.PrivateRoot(_env));
            if (path == null || !System.IO.File.Exists(path)) return null;
            using var wb = ExcelChecker.FromFile(path);
            return wb == null ? null : ExcelChecker.ToSheetJson(wb);
        }

        // GET: /PracticalTask/Starter/5  (starter file: only for learners who can open the exercise)
        public async Task<IActionResult> Starter(int id)
        {
            var access = await _access.GetExerciseAccessAsync(id, UserId);
            if (!access.CanView) return NotFound();

            var exercise = await Available().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            // With a time limit the file opens when the countdown starts (and stays open for review once submitting is closed).
            if (exercise != null && access.CanSubmit && await GetTimerAsync(exercise) is { HasLimit: true, Started: false })
            {
                TempData["Error"] = "Hãy bấm \"Bắt đầu làm bài\" để tải file đề.";
                return RedirectToAction(nameof(Details), new { id });
            }
            return exercise?.StarterFilePath == null
                ? NotFound()
                : SendPrivateFile(exercise.StarterFilePath, exercise.StarterFileName ?? "de-bai");
        }

        // GET: /PracticalTask/Sample/5  (reference solution: only for learners of a class whose assignment opened it)
        public async Task<IActionResult> Sample(int id)
        {
            var access = await _access.GetExerciseAccessAsync(id, UserId);
            if (!access.CanSeeSolution) return Forbid();

            var exercise = await Available().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            return exercise?.SampleResultFilePath == null
                ? NotFound()
                : SendPrivateFile(exercise.SampleResultFilePath, exercise.SampleResultFileName ?? "sample");
        }

        private IActionResult SendPrivateFile(string relativePath, string downloadName)
        {
            var fullPath = FileUploadHelper.ResolvePath(relativePath, FileUploadHelper.PrivateRoot(_env));
            if (fullPath == null || !System.IO.File.Exists(fullPath)) return NotFound();
            return PhysicalFile(fullPath, FileUploadHelper.ContentType(downloadName), downloadName);
        }
    }
}
