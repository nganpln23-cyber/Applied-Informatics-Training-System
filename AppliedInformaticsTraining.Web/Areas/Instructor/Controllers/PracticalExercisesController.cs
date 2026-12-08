using System.Security.Claims;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers
{
    [Area("Instructor")]
    // [Authorize(Roles = "Instructor,Admin")]
    public class PracticalExercisesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public PracticalExercisesController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /Instructor/PracticalExercises
        public async Task<IActionResult> Index(string? search, int? topicId)
        {
            var query = _context.PracticalExercises
                .Include(e => e.Checklists)
                .Include(e => e.Submissions)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(e => e.Title.Contains(search));

            if (topicId.HasValue)
                query = query.Where(e => e.TopicId == topicId.Value);

            var exercises = await query
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.TopicId = topicId;
            return View(exercises);
        }

        // GET: /Instructor/PracticalExercises/Create
        public IActionResult Create()
        {
            var model = new PracticalExerciseFormViewModel
            {
                Checklists = new List<ChecklistItemInput>
                {
                    new() { Criterion = "Formatting & Layout Accuracy", Points = 5m },
                    new() { Criterion = "Formulas & Data Processing Accuracy", Points = 5m }
                }
            };
            return View(model);
        }

        // POST: /Instructor/PracticalExercises/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PracticalExerciseFormViewModel model)
        {
            model.Checklists = model.Checklists
                .Where(c => !string.IsNullOrWhiteSpace(c.Criterion))
                .ToList();

            if (model.Checklists.Count == 0)
                ModelState.AddModelError(string.Empty, "Please add at least one grading criterion.");

            var totalChecklistPoints = model.Checklists.Sum(c => c.Points);
            if (totalChecklistPoints != model.MaxScore)
                ModelState.AddModelError(string.Empty, $"Total checklist points ({totalChecklistPoints}) must equal Max Score ({model.MaxScore}).");

            string? starterPath = null, starterName = null;
            string? samplePath = null, sampleName = null;

            if (model.StarterFile != null)
            {
                var upload = await FileUploadHelper.SaveFileAsync(model.StarterFile, "starters", _env.WebRootPath);
                if (!upload.IsSuccess)
                    ModelState.AddModelError(nameof(model.StarterFile), upload.ErrorMessage);
                else
                {
                    starterPath = upload.FilePath;
                    starterName = upload.OriginalFileName;
                }
            }

            if (model.SampleResultFile != null)
            {
                var upload = await FileUploadHelper.SaveFileAsync(model.SampleResultFile, "samples", _env.WebRootPath);
                if (!upload.IsSuccess)
                    ModelState.AddModelError(nameof(model.SampleResultFile), upload.ErrorMessage);
                else
                {
                    samplePath = upload.FilePath;
                    sampleName = upload.OriginalFileName;
                }
            }

            if (!ModelState.IsValid)
            {
                FileUploadHelper.DeleteFile(starterPath, _env.WebRootPath);
                FileUploadHelper.DeleteFile(samplePath, _env.WebRootPath);
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system-instructor";

            var exercise = new PracticalExercise
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                TopicId = model.TopicId,
                MaxScore = model.MaxScore,
                StarterFilePath = starterPath,
                StarterFileName = starterName,
                SampleResultFilePath = samplePath,
                SampleResultFileName = sampleName,
                CreatedById = userId,
                CreatedAt = DateTime.UtcNow,
                Checklists = model.Checklists.Select((c, index) => new GradingChecklist
                {
                    Criterion = c.Criterion.Trim(),
                    Points = c.Points,
                    OrderIndex = index + 1
                }).ToList()
            };

            _context.PracticalExercises.Add(exercise);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Practical exercise created successfully!";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Instructor/PracticalExercises/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var exercise = await _context.PracticalExercises
                .Include(e => e.Checklists.OrderBy(c => c.OrderIndex))
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();

            var model = new PracticalExerciseFormViewModel
            {
                Id = exercise.Id,
                Title = exercise.Title,
                Description = exercise.Description,
                TopicId = exercise.TopicId,
                MaxScore = exercise.MaxScore,
                ExistingStarterFileName = exercise.StarterFileName,
                ExistingStarterFilePath = exercise.StarterFilePath,
                ExistingSampleResultFileName = exercise.SampleResultFileName,
                ExistingSampleResultFilePath = exercise.SampleResultFilePath,
                Checklists = exercise.Checklists.Select(c => new ChecklistItemInput
                {
                    Id = c.Id,
                    Criterion = c.Criterion,
                    Points = c.Points
                }).ToList()
            };

            return View(model);
        }

        // POST: /Instructor/PracticalExercises/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PracticalExerciseFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var exercise = await _context.PracticalExercises
                .Include(e => e.Checklists)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();

            model.Checklists = model.Checklists
                .Where(c => !string.IsNullOrWhiteSpace(c.Criterion))
                .ToList();

            if (model.Checklists.Count == 0)
                ModelState.AddModelError(string.Empty, "Please add at least one grading criterion.");

            var totalChecklistPoints = model.Checklists.Sum(c => c.Points);
            if (totalChecklistPoints != model.MaxScore)
                ModelState.AddModelError(string.Empty, $"Total checklist points ({totalChecklistPoints}) must equal Max Score ({model.MaxScore}).");

            if (model.StarterFile != null)
            {
                var upload = await FileUploadHelper.SaveFileAsync(model.StarterFile, "starters", _env.WebRootPath);
                if (!upload.IsSuccess)
                    ModelState.AddModelError(nameof(model.StarterFile), upload.ErrorMessage);
                else
                {
                    FileUploadHelper.DeleteFile(exercise.StarterFilePath, _env.WebRootPath);
                    exercise.StarterFilePath = upload.FilePath;
                    exercise.StarterFileName = upload.OriginalFileName;
                }
            }

            if (model.SampleResultFile != null)
            {
                var upload = await FileUploadHelper.SaveFileAsync(model.SampleResultFile, "samples", _env.WebRootPath);
                if (!upload.IsSuccess)
                    ModelState.AddModelError(nameof(model.SampleResultFile), upload.ErrorMessage);
                else
                {
                    FileUploadHelper.DeleteFile(exercise.SampleResultFilePath, _env.WebRootPath);
                    exercise.SampleResultFilePath = upload.FilePath;
                    exercise.SampleResultFileName = upload.OriginalFileName;
                }
            }

            if (!ModelState.IsValid)
            {
                model.ExistingStarterFileName = exercise.StarterFileName;
                model.ExistingStarterFilePath = exercise.StarterFilePath;
                model.ExistingSampleResultFileName = exercise.SampleResultFileName;
                model.ExistingSampleResultFilePath = exercise.SampleResultFilePath;
                return View(model);
            }

            exercise.Title = model.Title.Trim();
            exercise.Description = model.Description.Trim();
            exercise.TopicId = model.TopicId;
            exercise.MaxScore = model.MaxScore;

            _context.GradingChecklists.RemoveRange(exercise.Checklists);
            exercise.Checklists = model.Checklists.Select((c, index) => new GradingChecklist
            {
                PracticalExerciseId = exercise.Id,
                Criterion = c.Criterion.Trim(),
                Points = c.Points,
                OrderIndex = index + 1
            }).ToList();

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Practical exercise updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Instructor/PracticalExercises/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var exercise = await _context.PracticalExercises.FindAsync(id);
            if (exercise != null)
            {
                FileUploadHelper.DeleteFile(exercise.StarterFilePath, _env.WebRootPath);
                FileUploadHelper.DeleteFile(exercise.SampleResultFilePath, _env.WebRootPath);
                _context.PracticalExercises.Remove(exercise);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Practical exercise deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Instructor/PracticalExercises/Submissions/5
        public async Task<IActionResult> Submissions(int id)
        {
            var exercise = await _context.PracticalExercises
                .Include(e => e.Submissions)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();
            return View(exercise);
        }

        // GET: /Instructor/PracticalExercises/Grade/10
        public async Task<IActionResult> Grade(int id)
        {
            var submission = await _context.PracticalSubmissions
                .Include(s => s.PracticalExercise)
                    .ThenInclude(e => e!.Checklists.OrderBy(c => c.OrderIndex))
                .Include(s => s.ChecklistScores)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission?.PracticalExercise == null) return NotFound();

            var existingScores = submission.ChecklistScores.ToDictionary(cs => cs.GradingChecklistId);

            var model = new GradeSubmissionViewModel
            {
                SubmissionId = submission.Id,
                PracticalExerciseId = submission.PracticalExerciseId,
                ExerciseTitle = submission.PracticalExercise.Title,
                LearnerName = submission.LearnerId,
                SubmittedAt = submission.SubmittedAt,
                SubmittedFileName = submission.OriginalFileName,
                SubmittedFilePath = submission.FilePath,
                MaxScore = submission.PracticalExercise.MaxScore,
                InstructorFeedback = submission.InstructorFeedback,
                ChecklistScores = submission.PracticalExercise.Checklists.Select(c =>
                {
                    existingScores.TryGetValue(c.Id, out var saved);
                    return new ChecklistGradeInput
                    {
                        ChecklistId = c.Id,
                        Criterion = c.Criterion,
                        MaxPoints = c.Points,
                        AwardedPoints = saved?.EarnedPoints ?? c.Points,
                        Note = saved?.Note
                    };
                }).ToList()
            };

            return View(model);
        }

        // POST: /Instructor/PracticalExercises/Grade/10
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Grade(int id, GradeSubmissionViewModel model)
        {
            if (id != model.SubmissionId) return BadRequest();

            var submission = await _context.PracticalSubmissions
                .Include(s => s.PracticalExercise)
                .Include(s => s.ChecklistScores)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission?.PracticalExercise == null) return NotFound();

            foreach (var item in model.ChecklistScores)
            {
                if (item.AwardedPoints < 0 || item.AwardedPoints > item.MaxPoints)
                {
                    ModelState.AddModelError(string.Empty, $"Score for '{item.Criterion}' must be between 0 and {item.MaxPoints}.");
                }
            }

            var totalScore = model.ChecklistScores.Sum(c => c.AwardedPoints);
            if (totalScore > submission.PracticalExercise.MaxScore)
            {
                ModelState.AddModelError(string.Empty, $"Total awarded score ({totalScore}) cannot exceed max score ({submission.PracticalExercise.MaxScore}).");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _context.SubmissionChecklistScores.RemoveRange(submission.ChecklistScores);

            submission.ChecklistScores = model.ChecklistScores.Select(c => new SubmissionChecklistScore
            {
                PracticalSubmissionId = submission.Id,
                GradingChecklistId = c.ChecklistId,
                EarnedPoints = c.AwardedPoints,
                Note = c.Note?.Trim()
            }).ToList();

            submission.TotalScore = totalScore;
            submission.InstructorFeedback = model.InstructorFeedback?.Trim();
            submission.Status = SubmissionStatus.Graded;
            submission.GradedAt = DateTime.UtcNow;
            submission.GradedById = User.FindFirstValue(ClaimTypes.NameIdentifier);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Grading results saved successfully!";
            return RedirectToAction(nameof(Submissions), new { id = submission.PracticalExerciseId });
        }
    }
}