using System.Security.Claims;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Controllers
{
    // [Authorize]
    public class PracticalTaskController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public PracticalTaskController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /PracticalTask
        public async Task<IActionResult> Index()
        {
            var exercises = await _context.PracticalExercises
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "test-learner";
            var submissions = await _context.PracticalSubmissions
                .Where(s => s.LearnerId == userId)
                .ToDictionaryAsync(s => s.PracticalExerciseId);

            ViewBag.UserSubmissions = submissions;
            return View(exercises);
        }

        // GET: /PracticalTask/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var exercise = await _context.PracticalExercises
                .Include(e => e.Checklists.OrderBy(c => c.OrderIndex))
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "test-learner";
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
            var exercise = await _context.PracticalExercises.FindAsync(practicalExerciseId);
            if (exercise == null) return NotFound();

            if (submissionFile == null || submissionFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a submission file to upload.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "test-learner";

            var existingSubmission = await _context.PracticalSubmissions
                .FirstOrDefaultAsync(s => s.PracticalExerciseId == practicalExerciseId && s.LearnerId == userId);

            if (existingSubmission != null && existingSubmission.Status == SubmissionStatus.Graded)
            {
                TempData["ErrorMessage"] = "This submission has already been graded and cannot be resubmitted.";
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            var upload = await FileUploadHelper.SaveFileAsync(submissionFile, "submissions", _env.WebRootPath);
            if (!upload.IsSuccess)
            {
                TempData["ErrorMessage"] = upload.ErrorMessage;
                return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
            }

            if (existingSubmission == null)
            {
                var submission = new PracticalSubmission
                {
                    PracticalExerciseId = practicalExerciseId,
                    LearnerId = userId,
                    FilePath = upload.FilePath,
                    OriginalFileName = upload.OriginalFileName,
                    SubmittedAt = DateTime.UtcNow,
                    Status = SubmissionStatus.Submitted
                };
                _context.PracticalSubmissions.Add(submission);
            }
            else
            {
                FileUploadHelper.DeleteFile(existingSubmission.FilePath, _env.WebRootPath);
                existingSubmission.FilePath = upload.FilePath;
                existingSubmission.OriginalFileName = upload.OriginalFileName;
                existingSubmission.SubmittedAt = DateTime.UtcNow;
                existingSubmission.Status = SubmissionStatus.Submitted;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Practical submission uploaded successfully!";
            return RedirectToAction(nameof(Details), new { id = practicalExerciseId });
        }
    }
}