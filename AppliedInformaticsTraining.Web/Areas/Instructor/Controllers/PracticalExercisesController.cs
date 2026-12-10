using System.Security.Claims;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers
{
    /// <summary>
    /// Instructor: practical exercises, checklists and grading (Member 4).
    /// Integration fixes: instructors only manage their own exercises, topics come from Member 1's Topic table,
    /// scores are validated against the checklist stored in the database (not values posted by the browser),
    /// files are served through authorized actions, exercises with submissions cannot be deleted, and every grade
    /// is recorded in learner progress through Member 5's IProgressService.
    /// </summary>
    [Area("Instructor")]
    [Authorize(Roles = AppRoles.Instructor)]
    public class PracticalExercisesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IProgressService _progress;
        private readonly IAuditService _audit;

        public PracticalExercisesController(ApplicationDbContext context, IWebHostEnvironment env,
            IProgressService progress, IAuditService audit)
        {
            _context = context;
            _env = env;
            _progress = progress;
            _audit = audit;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private string PrivateRoot => FileUploadHelper.PrivateRoot(_env);

        private IQueryable<PracticalExercise> Mine()
        {
            var userId = UserId;
            return _context.PracticalExercises.Where(e => e.CreatedById == userId);
        }

        private async Task LoadTopicsAsync(int? selected = null)
        {
            var topics = await _context.Topics.AsNoTracking()
                .Where(t => t.IsActive && t.Module!.IsActive)
                .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder).ThenBy(t => t.Name)
                .Select(t => new { t.TopicId, Name = t.Module!.Name + " / " + t.Name })
                .ToListAsync();
            ViewBag.Topics = new SelectList(topics, "TopicId", "Name", selected);
        }

        private async Task ValidateFormAsync(PracticalExerciseFormViewModel model)
        {
            model.Checklists = model.Checklists
                .Where(c => !string.IsNullOrWhiteSpace(c.Criterion))
                .ToList();

            if (model.Checklists.Count == 0)
                ModelState.AddModelError(string.Empty, "Please add at least one grading criterion.");

            var totalChecklistPoints = model.Checklists.Sum(c => c.Points);
            if (totalChecklistPoints != model.MaxScore)
                ModelState.AddModelError(string.Empty, $"Total checklist points ({totalChecklistPoints}) must equal Max Score ({model.MaxScore}).");

            if (!await _context.Topics.AnyAsync(t => t.TopicId == model.TopicId && t.IsActive && t.Module!.IsActive))
                ModelState.AddModelError(nameof(model.TopicId), "Choose an active topic.");
        }

        // GET: /Instructor/PracticalExercises
        public async Task<IActionResult> Index(string? search, int? topicId)
        {
            var query = Mine()
                .Include(e => e.Topic)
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
            await LoadTopicsAsync(topicId);
            return View(exercises);
        }

        // GET: /Instructor/PracticalExercises/Create
        public async Task<IActionResult> Create()
        {
            var model = new PracticalExerciseFormViewModel
            {
                Checklists = new List<ChecklistItemInput>
                {
                    new() { Criterion = "Formatting & Layout Accuracy", Points = 5m },
                    new() { Criterion = "Formulas & Data Processing Accuracy", Points = 5m }
                }
            };
            await LoadTopicsAsync();
            return View(model);
        }

        // POST: /Instructor/PracticalExercises/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PracticalExerciseFormViewModel model)
        {
            await ValidateFormAsync(model);

            string? starterPath = null, starterName = null;
            string? samplePath = null, sampleName = null;

            if (ModelState.IsValid && model.StarterFile != null)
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

            if (ModelState.IsValid && model.SampleResultFile != null)
            {
                var upload = await FileUploadHelper.SaveFileAsync(model.SampleResultFile, "samples", PrivateRoot);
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
                FileUploadHelper.DeleteFile(samplePath, PrivateRoot);
                await LoadTopicsAsync(model.TopicId);
                return View(model);
            }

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
                CreatedById = UserId,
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
            await _audit.LogAsync("Practical exercise created", $"Exercise #{exercise.Id}", exercise.Title);

            TempData["Success"] = "Practical exercise created successfully!";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Instructor/PracticalExercises/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var exercise = await Mine()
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

            await LoadTopicsAsync(exercise.TopicId);
            return View(model);
        }

        // POST: /Instructor/PracticalExercises/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PracticalExerciseFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var exercise = await Mine()
                .Include(e => e.Checklists)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();

            await ValidateFormAsync(model);

            // Criteria that already have scores cannot be removed (graded results refer to them).
            var keptIds = model.Checklists.Where(c => c.Id > 0).Select(c => c.Id).ToHashSet();
            var removed = exercise.Checklists.Where(c => !keptIds.Contains(c.Id)).Select(c => c.Id).ToList();
            if (removed.Count > 0 && await _context.SubmissionChecklistScores.AnyAsync(s => removed.Contains(s.GradingChecklistId)))
                ModelState.AddModelError(string.Empty, "A criterion that has already been used for grading cannot be removed. Edit it instead.");

            if (ModelState.IsValid && model.StarterFile != null)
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

            if (ModelState.IsValid && model.SampleResultFile != null)
            {
                var upload = await FileUploadHelper.SaveFileAsync(model.SampleResultFile, "samples", PrivateRoot);
                if (!upload.IsSuccess)
                    ModelState.AddModelError(nameof(model.SampleResultFile), upload.ErrorMessage);
                else
                {
                    FileUploadHelper.DeleteFile(exercise.SampleResultFilePath, PrivateRoot);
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
                await LoadTopicsAsync(model.TopicId);
                return View(model);
            }

            exercise.Title = model.Title.Trim();
            exercise.Description = model.Description.Trim();
            exercise.TopicId = model.TopicId;
            exercise.MaxScore = model.MaxScore;

            // Update criteria in place so existing grades keep pointing at the same rows.
            var byId = exercise.Checklists.ToDictionary(c => c.Id);
            _context.GradingChecklists.RemoveRange(exercise.Checklists.Where(c => removed.Contains(c.Id)));
            for (var i = 0; i < model.Checklists.Count; i++)
            {
                var input = model.Checklists[i];
                if (input.Id > 0 && byId.TryGetValue(input.Id, out var existing))
                {
                    existing.Criterion = input.Criterion.Trim();
                    existing.Points = input.Points;
                    existing.OrderIndex = i + 1;
                }
                else
                {
                    exercise.Checklists.Add(new GradingChecklist
                    {
                        PracticalExerciseId = exercise.Id,
                        Criterion = input.Criterion.Trim(),
                        Points = input.Points,
                        OrderIndex = i + 1
                    });
                }
            }

            await _context.SaveChangesAsync();
            await _audit.LogAsync("Practical exercise updated", $"Exercise #{exercise.Id}", exercise.Title);
            TempData["Success"] = "Practical exercise updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Instructor/PracticalExercises/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var exercise = await Mine().FirstOrDefaultAsync(e => e.Id == id);
            if (exercise == null) return NotFound();

            if (await _context.PracticalSubmissions.AnyAsync(s => s.PracticalExerciseId == id))
            {
                TempData["Error"] = "This exercise already has learner submissions and cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _context.PracticalExercises.Remove(exercise);
            await _context.SaveChangesAsync();
            FileUploadHelper.DeleteFile(exercise.StarterFilePath, _env.WebRootPath);
            FileUploadHelper.DeleteFile(exercise.SampleResultFilePath, PrivateRoot);
            await _audit.LogAsync("Practical exercise deleted", $"Exercise #{id}", exercise.Title);
            TempData["Success"] = "Practical exercise deleted.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Instructor/PracticalExercises/Submissions/5
        public async Task<IActionResult> Submissions(int id)
        {
            var exercise = await Mine()
                .Include(e => e.Submissions).ThenInclude(s => s.Learner)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();
            return View(exercise);
        }

        // GET: /Instructor/PracticalExercises/SubmissionFile/10
        public async Task<IActionResult> SubmissionFile(int id)
        {
            var userId = UserId;
            var submission = await _context.PracticalSubmissions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id && s.PracticalExercise.CreatedById == userId);
            return submission == null ? NotFound() : SendPrivateFile(submission.FilePath, submission.OriginalFileName);
        }

        // GET: /Instructor/PracticalExercises/SampleFile/5
        public async Task<IActionResult> SampleFile(int id)
        {
            var exercise = await Mine().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            return exercise?.SampleResultFilePath == null
                ? NotFound()
                : SendPrivateFile(exercise.SampleResultFilePath, exercise.SampleResultFileName ?? "sample");
        }

        private IActionResult SendPrivateFile(string relativePath, string downloadName)
        {
            var fullPath = FileUploadHelper.ResolvePath(relativePath, PrivateRoot);
            if (fullPath == null || !System.IO.File.Exists(fullPath)) return NotFound();
            return PhysicalFile(fullPath, FileUploadHelper.ContentType(downloadName), downloadName);
        }

        private async Task<PracticalSubmission?> LoadSubmissionAsync(int id)
        {
            var userId = UserId;
            return await _context.PracticalSubmissions
                .Include(s => s.Learner)
                .Include(s => s.PracticalExercise)
                    .ThenInclude(e => e!.Checklists.OrderBy(c => c.OrderIndex))
                .Include(s => s.ChecklistScores)
                .FirstOrDefaultAsync(s => s.Id == id && s.PracticalExercise.CreatedById == userId);
        }

        private static GradeSubmissionViewModel BuildGradeModel(PracticalSubmission submission)
        {
            var existingScores = submission.ChecklistScores.ToDictionary(cs => cs.GradingChecklistId);
            return new GradeSubmissionViewModel
            {
                SubmissionId = submission.Id,
                PracticalExerciseId = submission.PracticalExerciseId,
                ExerciseTitle = submission.PracticalExercise.Title,
                LearnerName = submission.Learner?.FullName ?? submission.LearnerId,
                SubmittedAt = submission.SubmittedAt,
                SubmittedFileName = submission.OriginalFileName,
                SubmittedFilePath = string.Empty, // files are served by SubmissionFile, never by path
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
        }

        // GET: /Instructor/PracticalExercises/Grade/10
        public async Task<IActionResult> Grade(int id)
        {
            var submission = await LoadSubmissionAsync(id);
            if (submission == null) return NotFound();
            return View(BuildGradeModel(submission));
        }

        // POST: /Instructor/PracticalExercises/Grade/10
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Grade(int id, GradeSubmissionViewModel model)
        {
            if (id != model.SubmissionId) return BadRequest();

            var submission = await LoadSubmissionAsync(id);
            if (submission == null) return NotFound();

            // Validate against the criteria stored in the database, not the hidden fields posted by the browser.
            var criteria = submission.PracticalExercise.Checklists.ToDictionary(c => c.Id);
            var posted = model.ChecklistScores.ToDictionary(c => c.ChecklistId, c => c);
            if (posted.Count != criteria.Count || posted.Keys.Any(k => !criteria.ContainsKey(k)))
                ModelState.AddModelError(string.Empty, "The checklist changed while you were grading. Please reload the page.");

            foreach (var (checklistId, item) in posted)
            {
                if (criteria.TryGetValue(checklistId, out var criterion)
                    && (item.AwardedPoints < 0 || item.AwardedPoints > criterion.Points))
                {
                    ModelState.AddModelError(string.Empty, $"Score for '{criterion.Criterion}' must be between 0 and {criterion.Points}.");
                }
            }

            var totalScore = posted.Values.Sum(c => c.AwardedPoints);
            if (totalScore > submission.PracticalExercise.MaxScore)
                ModelState.AddModelError(string.Empty, $"Total awarded score ({totalScore}) cannot exceed max score ({submission.PracticalExercise.MaxScore}).");

            if (!ModelState.IsValid)
            {
                var again = BuildGradeModel(submission);
                again.InstructorFeedback = model.InstructorFeedback;
                foreach (var row in again.ChecklistScores)
                {
                    if (posted.TryGetValue(row.ChecklistId, out var p)) { row.AwardedPoints = p.AwardedPoints; row.Note = p.Note; }
                }
                return View(again);
            }

            var wasGraded = submission.Status == SubmissionStatus.Graded;
            _context.SubmissionChecklistScores.RemoveRange(submission.ChecklistScores);
            await _context.SaveChangesAsync();

            submission.ChecklistScores = posted.Values.Select(c => new SubmissionChecklistScore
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
            submission.GradedById = UserId;

            await _context.SaveChangesAsync();

            // Member 5 integration: practical result counts towards topic progress (re-grading replaces it).
            await _progress.RecordPracticalResultAsync(submission.LearnerId, submission.PracticalExercise.TopicId,
                totalScore, submission.PracticalExercise.MaxScore, submissionId: submission.Id);
            await _audit.LogAsync(wasGraded ? "Practical submission re-graded" : "Practical submission graded",
                $"Submission #{submission.Id}", $"{submission.PracticalExercise.Title}: {totalScore}/{submission.PracticalExercise.MaxScore}");

            TempData["Success"] = "Grading results saved successfully!";
            return RedirectToAction(nameof(Submissions), new { id = submission.PracticalExerciseId });
        }
    }
}
