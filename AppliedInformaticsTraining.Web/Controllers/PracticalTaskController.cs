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

        public PracticalTaskController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        /// <summary>Exercises whose topic and module are active.</summary>
        private IQueryable<PracticalExercise> Available() =>
            _context.PracticalExercises.Where(e => e.Topic != null && e.Topic.IsActive && e.Topic.Module!.IsActive);

        // GET: /PracticalTask
        public async Task<IActionResult> Index()
        {
            var exercises = await Available()
                .Include(e => e.Topic)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            var userId = UserId;
            var submissions = await _context.PracticalSubmissions
                .Where(s => s.LearnerId == userId)
                .ToDictionaryAsync(s => s.PracticalExerciseId);

            ViewBag.UserSubmissions = submissions;
            return View(exercises);
        }

        // GET: /PracticalTask/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var exercise = await Available()
                .Include(e => e.Topic)
                .Include(e => e.Checklists.OrderBy(c => c.OrderIndex))
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();

            var userId = UserId;
            var submission = await _context.PracticalSubmissions
                .Include(s => s.ChecklistScores)
                    .ThenInclude(cs => cs.GradingChecklist)
                .FirstOrDefaultAsync(s => s.PracticalExerciseId == id && s.LearnerId == userId);

            ViewBag.Submission = submission;
            return View(exercise);
        }

        // POST: /PracticalTask/Submit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int practicalExerciseId, IFormFile? submissionFile)
        {
            var exercise = await Available().FirstOrDefaultAsync(e => e.Id == practicalExerciseId);
            if (exercise == null) return NotFound();

            if (submissionFile == null || submissionFile.Length == 0)
            {
                TempData["Error"] = "Please select a submission file to upload.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            var userId = UserId;
            var existingSubmission = await _context.PracticalSubmissions
                .FirstOrDefaultAsync(s => s.PracticalExerciseId == practicalExerciseId && s.LearnerId == userId);

            if (existingSubmission != null && existingSubmission.Status == SubmissionStatus.Graded)
            {
                TempData["Error"] = "This submission has already been graded and cannot be resubmitted.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            var privateRoot = FileUploadHelper.PrivateRoot(_env);
            var upload = await FileUploadHelper.SaveFileAsync(submissionFile, "submissions", privateRoot,
                FileUploadHelper.OfficeExtensions);
            if (!upload.IsSuccess)
            {
                TempData["Error"] = upload.ErrorMessage;
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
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
                    SubmittedAt = DateTime.UtcNow,
                    Status = SubmissionStatus.Submitted
                });
            }
            else
            {
                oldFile = existingSubmission.FilePath;
                existingSubmission.FilePath = upload.FilePath;
                existingSubmission.OriginalFileName = upload.OriginalFileName;
                existingSubmission.SubmittedAt = DateTime.UtcNow;
                existingSubmission.Status = SubmissionStatus.Submitted;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Two uploads at the same moment: the unique index (exercise, learner) keeps only one.
                FileUploadHelper.DeleteFile(upload.FilePath, privateRoot);
                TempData["Error"] = "Your submission was already being saved. Please refresh the page.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            FileUploadHelper.DeleteFile(oldFile, privateRoot);
            TempData["Success"] = "Practical submission uploaded successfully!";
            return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
        }

        // GET: /PracticalTask/MyFile/5  (the learner's own submitted file for exercise 5)
        public async Task<IActionResult> MyFile(int id)
        {
            var userId = UserId;
            var submission = await _context.PracticalSubmissions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.PracticalExerciseId == id && s.LearnerId == userId);
            return submission == null ? NotFound() : SendPrivateFile(submission.FilePath, submission.OriginalFileName);
        }

        // GET: /PracticalTask/Sample/5  (sample solution, only after the learner's work was graded)
        public async Task<IActionResult> Sample(int id)
        {
            var userId = UserId;
            var graded = await _context.PracticalSubmissions.AnyAsync(s =>
                s.PracticalExerciseId == id && s.LearnerId == userId && s.Status == SubmissionStatus.Graded);
            if (!graded) return Forbid();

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
