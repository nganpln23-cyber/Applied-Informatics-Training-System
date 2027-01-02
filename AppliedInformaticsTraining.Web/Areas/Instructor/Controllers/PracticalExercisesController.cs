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
    // Role check: AreaAuthorizationConvention (Instructor area = Instructor role, Admin area = Admin role). No class-level
    // [Authorize(Roles = ...)] here, because the Admin subclass inherits attributes and two role attributes would both apply.
    [Area("Instructor")]
    public class PracticalExercisesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IProgressService _progress;
        private readonly IAuditService _audit;
        private readonly IPracticalAccessService _access;

        public PracticalExercisesController(ApplicationDbContext context, IWebHostEnvironment env,
            IProgressService progress, IAuditService audit, IPracticalAccessService access)
        {
            _access = access;
            _context = context;
            _env = env;
            _progress = progress;
            _audit = audit;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private string PrivateRoot => FileUploadHelper.PrivateRoot(_env);

        /// <summary>True in the Admin subclass (Areas/Admin/Controllers/PracticalExercisesController): every exercise, every submission.</summary>
        protected virtual bool IsAdmin => false;

        private IQueryable<PracticalExercise> Mine()
        {
            if (IsAdmin) return _context.PracticalExercises;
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

        private static readonly System.Text.RegularExpressions.Regex CellAddress =
            new(@"^('?[^!']{1,31}'?!)?[A-Z]{1,3}[0-9]{1,7}$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private async Task ValidateFormAsync(PracticalExerciseFormViewModel model)
        {
            model.Checklists = model.Checklists
                .Where(c => !string.IsNullOrWhiteSpace(c.Criterion))
                .ToList();

            if (model.Checklists.Count == 0)
                ModelState.AddModelError(string.Empty, "Vui lòng thêm ít nhất một tiêu chí chấm.");

            var totalChecklistPoints = model.Checklists.Sum(c => c.Points);
            if (totalChecklistPoints != model.MaxScore)
                ModelState.AddModelError(string.Empty, $"Tổng điểm các tiêu chí ({totalChecklistPoints}) phải bằng điểm tối đa ({model.MaxScore}).");

            if (!await _context.Topics.AnyAsync(t => t.TopicId == model.TopicId && t.IsActive && t.Module!.IsActive))
                ModelState.AddModelError(nameof(model.TopicId), "Hãy chọn một chủ đề đang hoạt động.");

            for (var i = 0; i < model.Checklists.Count; i++)
            {
                var c = model.Checklists[i];
                c.CheckRule = Blank(c.CheckRule);
                if (c.CheckRule != null)
                {
                    // A rule looks at the whole file: no cell or formula.
                    c.CheckCell = c.ExpectedFormula = null;
                    c.ExpectedValue = Blank(c.ExpectedValue);
                    var error = OfficeExams.OfficeRules.Validate(c.CheckRule, c.ExpectedValue, model.OfficeApp);
                    if (error != null) ModelState.AddModelError(string.Empty, $"Tiêu chí {i + 1}: {error}");
                    continue;
                }
                c.CheckCell = Blank(c.CheckCell)?.Replace("$", "").ToUpperInvariant();
                c.ExpectedFormula = Blank(c.ExpectedFormula);
                c.ExpectedValue = Blank(c.ExpectedValue);
                if (c.CheckCell != null && !CellAddress.IsMatch(c.CheckCell))
                    ModelState.AddModelError(string.Empty, $"Tiêu chí {i + 1}: ô kiểm tra \"{c.CheckCell}\" không hợp lệ (ví dụ đúng: E2 hoặc Sheet1!E2).");
                if (c.CheckCell == null && (c.ExpectedFormula != null || c.ExpectedValue != null))
                    ModelState.AddModelError(string.Empty, $"Tiêu chí {i + 1}: hãy nhập ô cần kiểm tra cho công thức / giá trị mong đợi.");
            }

            var sheet = ExcelChecker.ValidateSheet(model.SheetTemplate);
            if (!sheet.Ok) ModelState.AddModelError(nameof(model.SheetTemplate), sheet.Error!);
            model.SheetTemplate = model.OfficeApp == OfficeApp.Excel ? sheet.Json : null;
        }

        // GET: /Instructor/PracticalExercises (also /Admin/PracticalExercises)
        public async Task<IActionResult> Index(string? search, int? topicId, OfficeApp? app, int page = 1)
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

            if (app.HasValue)
                query = query.Where(e => e.OfficeApp == app.Value);

            var exercises = await PaginatedList<PracticalExercise>.CreateAsync(
                query.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id), page, 20);
            ViewBag.App = app;
            ViewBag.IsAdmin = IsAdmin;
            var creatorIds = exercises.Items.Select(e => e.CreatedById).Distinct().ToList();
            ViewBag.Creators = await _context.Users.AsNoTracking().Where(u => creatorIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName);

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
                    new() { Criterion = "Định dạng và bố cục chính xác", Points = 5m },
                    new() { Criterion = "Công thức và xử lý dữ liệu chính xác", Points = 5m }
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
                var upload = await FileUploadHelper.SaveFileAsync(model.StarterFile, "starters", PrivateRoot);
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
                FileUploadHelper.DeleteFile(starterPath, PrivateRoot);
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
                TimeLimitMinutes = model.TimeLimitMinutes,
                OfficeApp = model.OfficeApp,
                SolutionNote = string.IsNullOrWhiteSpace(model.SolutionNote) ? null : model.SolutionNote.Trim(),
                SheetTemplate = model.SheetTemplate,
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
                    CheckRule = c.CheckRule,
                    CheckCell = c.CheckCell,
                    ExpectedFormula = c.ExpectedFormula,
                    ExpectedValue = c.ExpectedValue,
                    OrderIndex = index + 1
                }).ToList()
            };

            _context.PracticalExercises.Add(exercise);
            await _context.SaveChangesAsync();
            await _audit.LogAsync("Practical exercise created", $"Exercise #{exercise.Id}", exercise.Title);

            TempData["Success"] = "Đã tạo bài thực hành!";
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
                TimeLimitMinutes = exercise.TimeLimitMinutes,
                OfficeApp = exercise.OfficeApp,
                SolutionNote = exercise.SolutionNote,
                SheetTemplate = exercise.SheetTemplate,
                ExistingStarterFileName = exercise.StarterFileName,
                ExistingStarterFilePath = exercise.StarterFilePath,
                ExistingSampleResultFileName = exercise.SampleResultFileName,
                ExistingSampleResultFilePath = exercise.SampleResultFilePath,
                Checklists = exercise.Checklists.Select(c => new ChecklistItemInput
                {
                    Id = c.Id,
                    Criterion = c.Criterion,
                    Points = c.Points,
                    CheckRule = c.CheckRule,
                    CheckCell = c.CheckCell,
                    ExpectedFormula = c.ExpectedFormula,
                    ExpectedValue = c.ExpectedValue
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
                ModelState.AddModelError(string.Empty, "Không thể xoá tiêu chí đã được dùng để chấm. Hãy sửa tiêu chí đó.");

            if (ModelState.IsValid && model.StarterFile != null)
            {
                var upload = await FileUploadHelper.SaveFileAsync(model.StarterFile, "starters", PrivateRoot);
                if (!upload.IsSuccess)
                    ModelState.AddModelError(nameof(model.StarterFile), upload.ErrorMessage);
                else
                {
                    FileUploadHelper.DeleteFile(exercise.StarterFilePath, PrivateRoot);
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
            exercise.TimeLimitMinutes = model.TimeLimitMinutes;
            exercise.OfficeApp = model.OfficeApp;
            exercise.SolutionNote = string.IsNullOrWhiteSpace(model.SolutionNote) ? null : model.SolutionNote.Trim();
            exercise.SheetTemplate = model.SheetTemplate;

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
                    existing.CheckRule = input.CheckRule;
                    existing.CheckCell = input.CheckCell;
                    existing.ExpectedFormula = input.ExpectedFormula;
                    existing.ExpectedValue = input.ExpectedValue;
                    existing.OrderIndex = i + 1;
                }
                else
                {
                    exercise.Checklists.Add(new GradingChecklist
                    {
                        PracticalExerciseId = exercise.Id,
                        Criterion = input.Criterion.Trim(),
                        Points = input.Points,
                        CheckRule = input.CheckRule,
                        CheckCell = input.CheckCell,
                        ExpectedFormula = input.ExpectedFormula,
                        ExpectedValue = input.ExpectedValue,
                        OrderIndex = i + 1
                    });
                }
            }

            await _context.SaveChangesAsync();
            await _audit.LogAsync("Practical exercise updated", $"Exercise #{exercise.Id}", exercise.Title);
            TempData["Success"] = "Đã cập nhật bài thực hành!";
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
                TempData["Error"] = "Bài thực hành đã có học viên nộp bài nên không thể xoá.";
                return RedirectToAction(nameof(Index));
            }

            if (await _context.PracticeSetItems.AnyAsync(i => i.PracticalExerciseId == id))
            {
                TempData["Error"] = "Bài thực hành đang nằm trong một đề luyện tập. Hãy bỏ bài khỏi đề trước khi xoá.";
                return RedirectToAction(nameof(Index));
            }

            _context.PracticalExercises.Remove(exercise);
            await _context.SaveChangesAsync();
            FileUploadHelper.DeleteFile(exercise.StarterFilePath, PrivateRoot);
            FileUploadHelper.DeleteFile(exercise.SampleResultFilePath, PrivateRoot);
            await _audit.LogAsync("Practical exercise deleted", $"Exercise #{id}", exercise.Title);
            TempData["Success"] = "Đã xoá bài thực hành.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Instructor/PracticalExercises/Submissions/5
        public async Task<IActionResult> Submissions(int id)
        {
            var exercise = await Mine()
                .Include(e => e.Submissions).ThenInclude(s => s.Learner)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exercise == null) return NotFound();
            // Started an exercise with a time limit but has nothing submitted (may have run out of time).
            var submitted = exercise.Submissions.Select(s => s.LearnerId).ToList();
            ViewBag.NotSubmitted = await _context.PracticalStarts.AsNoTracking().Include(s => s.Learner)
                .Where(s => s.PracticalExerciseId == id && !submitted.Contains(s.LearnerId)).OrderBy(s => s.StartedAt).ToListAsync();
            return View(exercise);
        }

        // POST: /Instructor/PracticalExercises/ResetTime/5  (gives a learner the full time again)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetTime(int id, string learnerId)
        {
            var exercise = await Mine().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (exercise == null) return NotFound();
            var start = await _context.PracticalStarts.FirstOrDefaultAsync(s => s.PracticalExerciseId == id && s.LearnerId == learnerId);
            if (start != null)
            {
                _context.PracticalStarts.Remove(start);
                await _context.SaveChangesAsync();
                await _audit.LogAsync("Practical time reset", $"Exercise #{id}", exercise.Title);
            }
            TempData["Success"] = "Học viên có thể bắt đầu làm lại bài này.";
            return RedirectToAction(nameof(Submissions), new { id });
        }

        // GET: /Instructor/PracticalExercises/SubmissionFile/10
        // GET: /Instructor/PracticalExercises/SubmissionSheet/5  (online spreadsheet of submission 5 as .xlsx)
        public async Task<IActionResult> SubmissionSheet(int id)
        {
            var userId = UserId;
            var submission = await _context.PracticalSubmissions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (submission != null && !IsAdmin && !await _access.CanGradeAsync(submission.PracticalExerciseId, submission.LearnerId, userId))
                submission = null;
            return submission?.SheetContent == null ? NotFound()
                : File(ExcelChecker.ToXlsx(submission.SheetContent), FileUploadHelper.ContentType("a.xlsx"), $"bai-lam-{submission.Id}.xlsx");
        }

        /// <summary>
        /// Automatic check of the answer (Excel cells and formulas, rules on the Word / Excel / PowerPoint file).
        /// On a first grading, criteria that pass get full points and failing ones 0 as a suggestion the grader can change.
        /// </summary>
        private void ApplyAutoCheck(PracticalSubmission submission, GradeSubmissionViewModel model, bool prefill)
        {
            model.HasSheet = submission.SheetContent != null;
            model.SheetContent = submission.SheetContent;
            (model.AutoChecks, model.AutoCheckError) = PracticalAutoChecker.Check(submission.PracticalExercise, submission, PrivateRoot);
            if (!prefill) return;
            var byId = model.AutoChecks.ToDictionary(r => r.ChecklistId);
            foreach (var score in model.ChecklistScores)
            {
                if (!byId.TryGetValue(score.ChecklistId, out var r)) continue;
                score.AwardedPoints = r.Passed ? score.MaxPoints : 0;
                score.Note ??= r.Passed ? "Tự kiểm tra: đạt" : "Tự kiểm tra: " + r.Message;
            }
        }

        public async Task<IActionResult> SubmissionFile(int id)
        {
            var userId = UserId;
            var submission = await _context.PracticalSubmissions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (submission != null && !IsAdmin && !await _access.CanGradeAsync(submission.PracticalExerciseId, submission.LearnerId, userId))
                submission = null;
            return submission?.FilePath == null ? NotFound() : SendPrivateFile(submission.FilePath, submission.OriginalFileName ?? "bai-lam");
        }

        // GET: /Instructor/PracticalExercises/StarterFile/5
        public async Task<IActionResult> StarterFile(int id)
        {
            var exercise = await Mine().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            return exercise?.StarterFilePath == null
                ? NotFound()
                : SendPrivateFile(exercise.StarterFilePath, exercise.StarterFileName ?? "de-bai");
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
            var submission = await _context.PracticalSubmissions
                .Include(s => s.Learner)
                .Include(s => s.PracticalExercise)
                    .ThenInclude(e => e!.Checklists.OrderBy(c => c.OrderIndex))
                .Include(s => s.ChecklistScores)
                .FirstOrDefaultAsync(s => s.Id == id);
            // The exercise author, or the instructor of a class the practice set with this exercise is assigned to.
            return submission != null && (IsAdmin || await _access.CanGradeAsync(submission.PracticalExerciseId, submission.LearnerId, userId))
                ? submission : null;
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
                SubmittedFileName = submission.OriginalFileName ?? string.Empty,
                OnlineContent = submission.OnlineContent,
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
            var model = BuildGradeModel(submission);
            ApplyAutoCheck(submission, model, prefill: submission.ChecklistScores.Count == 0);
            return View(model);
        }

        // POST: /Instructor/PracticalExercises/Grade/10
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Grade(int id, GradeSubmissionViewModel model, string? returnUrl = null)
        {
            if (id != model.SubmissionId) return BadRequest();

            var submission = await LoadSubmissionAsync(id);
            if (submission == null) return NotFound();

            // Validate against the criteria stored in the database, not the hidden fields posted by the browser.
            var criteria = submission.PracticalExercise.Checklists.ToDictionary(c => c.Id);
            var posted = model.ChecklistScores.ToDictionary(c => c.ChecklistId, c => c);
            if (posted.Count != criteria.Count || posted.Keys.Any(k => !criteria.ContainsKey(k)))
                ModelState.AddModelError(string.Empty, "Tiêu chí chấm đã thay đổi trong lúc bạn chấm. Vui lòng tải lại trang.");

            foreach (var (checklistId, item) in posted)
            {
                if (criteria.TryGetValue(checklistId, out var criterion)
                    && (item.AwardedPoints < 0 || item.AwardedPoints > criterion.Points))
                {
                    ModelState.AddModelError(string.Empty, $"Điểm của '{criterion.Criterion}' phải từ 0 đến {criterion.Points}.");
                }
            }

            var totalScore = posted.Values.Sum(c => c.AwardedPoints);
            if (totalScore > submission.PracticalExercise.MaxScore)
                ModelState.AddModelError(string.Empty, $"Tổng điểm chấm ({totalScore}) không được vượt quá điểm tối đa ({submission.PracticalExercise.MaxScore}).");

            if (!ModelState.IsValid)
            {
                var again = BuildGradeModel(submission);
                ApplyAutoCheck(submission, again, prefill: false);
                again.InstructorFeedback = model.InstructorFeedback;
                foreach (var row in again.ChecklistScores)
                {
                    if (posted.TryGetValue(row.ChecklistId, out var p)) { row.AwardedPoints = p.AwardedPoints; row.Note = p.Note; }
                }
                return View(again);
            }

            var wasGraded = submission.Status == SubmissionStatus.Graded;
            var oldScore = submission.TotalScore;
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
                $"Submission #{submission.Id}", wasGraded
                    ? $"{submission.PracticalExercise.Title}: điểm cũ {oldScore:0.##}/{submission.PracticalExercise.MaxScore} → điểm mới {totalScore:0.##}/{submission.PracticalExercise.MaxScore}"
                    : $"{submission.PracticalExercise.Title}: {totalScore}/{submission.PracticalExercise.MaxScore}");

            TempData["Success"] = "Đã lưu kết quả chấm!";
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction(nameof(Submissions), new { id = submission.PracticalExerciseId });
        }
    }
}
