using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Dashboard;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class InstructorDashboardService(ApplicationDbContext db, IExamManagementService exams, IOptions<ProgressOptions> options)
    : IInstructorDashboardService
{
    public async Task<InstructorDashboardViewModel> GetAsync(string instructorId, CancellationToken ct = default)
    {
        var opt = options.Value;
        var today = DateTime.Today;
        var name = await db.Users.Where(u => u.Id == instructorId).Select(u => u.FullName).FirstOrDefaultAsync(ct) ?? "";

        var classes = (await db.Classes.AsNoTracking().Where(c => c.InstructorId == instructorId)
                .OrderByDescending(c => c.StartDate)
                .Select(c => new { c.ClassId, c.Code, c.Name, c.LockMode, c.StartDate, c.EndDate,
                    Learners = c.Enrollments.Count(e => !e.IsDeleted) })
                .ToListAsync(ct))
            .Select(c => new DashboardClassRow(c.ClassId, c.Code, c.Name, c.Learners,
                ClassLockRules.IsLocked(c.LockMode, c.EndDate, today), c.StartDate, c.EndDate))
            .ToList();
        var classIds = classes.Select(c => c.ClassId).ToList();

        var learnerIds = db.ClassEnrollments.Where(e => classIds.Contains(e.ClassId) && !e.IsDeleted).Select(e => e.LearnerId);
        var learnerCount = await learnerIds.Distinct().CountAsync(ct);

        // Submissions this instructor can grade: own exercises, or exercises of sets assigned to their classes.
        var gradable = db.PracticalSubmissions.AsNoTracking()
            .Where(s => s.Status == SubmissionStatus.Submitted
                        && (s.PracticalExercise.CreatedById == instructorId
                            || db.PracticeAssignments.Any(a => classIds.Contains(a.ClassId)
                                                               && a.PracticeSet!.Items.Any(i => i.PracticalExerciseId == s.PracticalExerciseId)
                                                               && a.Class!.Enrollments.Any(en => en.LearnerId == s.LearnerId && !en.IsDeleted))));
        var pending = await gradable.CountAsync(ct);
        var waiting = await gradable.OrderBy(s => s.SubmittedAt).Take(6)
            .Select(s => new DashboardSubmissionRow(s.Id, s.Learner!.FullName, s.PracticalExercise.Title, s.SubmittedAt))
            .ToListAsync(ct);

        var sessions = await db.ClassSessions.AsNoTracking()
            .Where(s => classIds.Contains(s.ClassId) && s.Date >= today && s.Date < today.AddDays(8))
            .OrderBy(s => s.Date).ThenBy(s => s.StartTime).Take(6)
            .Select(s => new DashboardSessionRow(s.ClassId, s.Class!.Code, s.SessionNumber, s.Date, s.StartTime, s.EndTime, s.Room, s.Content))
            .ToListAsync(ct);

        var atRisk = await db.LearnerTopicProgress.AsNoTracking()
            .Where(p => learnerIds.Contains(p.LearnerId) && p.AnsweredCount >= opt.MinAnswersForWeakness && p.Accuracy < opt.WeakAccuracy)
            .OrderBy(p => p.Accuracy).Take(6)
            .Select(p => new DashboardAtRiskRow(p.Learner!.FullName, p.Learner.UserName ?? "", p.Topic!.Name, p.Accuracy, p.AnsweredCount))
            .ToListAsync(ct);

        var now = DateTime.Now;
        var due = await db.PracticeAssignments.AsNoTracking()
            .Where(a => classIds.Contains(a.ClassId) && a.DueAt != null && a.DueAt >= now && a.DueAt < now.AddDays(7))
            .OrderBy(a => a.DueAt).Take(5)
            .Select(a => new DashboardDueRow(a.PracticeSetId, a.Id, a.PracticeSet!.Title, a.Class!.Code, a.DueAt!.Value))
            .ToListAsync(ct);

        var mine = db.Exams.AsNoTracking().Where(e => (e.AssignedToId ?? e.CreatedById) == instructorId);

        return new InstructorDashboardViewModel
        {
            FullName = name,
            ClassCount = classes.Count,
            OpenClassCount = classes.Count(c => !c.IsLocked),
            LearnerCount = learnerCount,
            PendingGrading = pending,
            ReviewQueue = await exams.CountReviewQueueAsync(instructorId, false, ct),
            DraftExams = await mine.CountAsync(e => e.Status == ExamStatus.Draft, ct),
            RejectedExams = await mine.CountAsync(e => e.Status == ExamStatus.Rejected, ct),
            PendingRemovalRequests = await db.EnrollmentRemovalRequests.CountAsync(r => r.RequestedById == instructorId && r.Status == RequestStatus.Pending, ct),
            QuestionCount = await db.Questions.CountAsync(q => q.CreatedById == instructorId, ct),
            ExerciseCount = await db.PracticalExercises.CountAsync(e => e.CreatedById == instructorId, ct),
            Classes = classes,
            UpcomingSessions = sessions,
            WaitingSubmissions = waiting,
            AtRisk = atRisk,
            DueSoon = due,
            WeakAccuracy = opt.WeakAccuracy
        };
    }
}
