using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>The single shared DbContext of the team. Add new DbSet properties here (do not create another context).</summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> AnswerOptions => Set<AnswerOption>();

    // Member 5: progress, adaptive practice and AI usage.
    public DbSet<LearningActivity> LearningActivities => Set<LearningActivity>();
    public DbSet<LearnerTopicProgress> LearnerTopicProgress => Set<LearnerTopicProgress>();
    public DbSet<ReviewItem> ReviewItems => Set<ReviewItem>();
    public DbSet<AIUsageLog> AIUsageLogs => Set<AIUsageLog>();

    // Member 3: practice mode, exams, attempts and grading.
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamTopicRule> ExamTopicRules => Set<ExamTopicRule>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<AttemptQuestion> AttemptQuestions => Set<AttemptQuestion>();
    public DbSet<AttemptQuestionOption> AttemptQuestionOptions => Set<AttemptQuestionOption>();
    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();

    // Member 4: practical exercises, checklists and submissions.
    public DbSet<PracticalExercise> PracticalExercises => Set<PracticalExercise>();
    public DbSet<GradingChecklist> GradingChecklists => Set<GradingChecklist>();
    public DbSet<PracticalSubmission> PracticalSubmissions => Set<PracticalSubmission>();
    public DbSet<PracticalStart> PracticalStarts => Set<PracticalStart>();
    public DbSet<SubmissionChecklistScore> SubmissionChecklistScores => Set<SubmissionChecklistScore>();

    // Classes: subject -> classes, one instructor, enrolled learners, timetable, lock / soft delete.
    public DbSet<CourseClass> Classes => Set<CourseClass>();
    public DbSet<ClassEnrollment> ClassEnrollments => Set<ClassEnrollment>();
    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
    public DbSet<EnrollmentRemovalRequest> EnrollmentRemovalRequests => Set<EnrollmentRemovalRequest>();

    // Exam approval workflow (B5)
    public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>();
    public DbSet<ExamClass> ExamClasses => Set<ExamClass>();
    public DbSet<ExamReviewHistory> ExamReviewHistory => Set<ExamReviewHistory>();

    // Practice sets from the practical bank (B4, B6)
    public DbSet<PracticeSet> PracticeSets => Set<PracticeSet>();
    public DbSet<PracticeSetItem> PracticeSetItems => Set<PracticeSetItem>();
    public DbSet<PracticeAssignment> PracticeAssignments => Set<PracticeAssignment>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonSlide> LessonSlides => Set<LessonSlide>();
    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();

    // Review games and quick quiz with leaderboard (GĐ12)
    public DbSet<StudyGame> StudyGames => Set<StudyGame>();
    public DbSet<StudyGameItem> StudyGameItems => Set<StudyGameItem>();
    public DbSet<StudyGamePlay> StudyGamePlays => Set<StudyGamePlay>();
    public DbSet<QuickQuizRun> QuickQuizRuns => Set<QuickQuizRun>();

    // Exams done in Word, Excel or PowerPoint (the exams themselves are in OfficeExams)
    public DbSet<OfficeExamAttempt> OfficeExamAttempts => Set<OfficeExamAttempt>();
    public DbSet<OfficeExamFile> OfficeExamFiles => Set<OfficeExamFile>();

    // Study plan from a target exam date (A06)
    public DbSet<StudyPlan> StudyPlans => Set<StudyPlan>();
    public DbSet<StudyPlanItem> StudyPlanItems => Set<StudyPlanItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Picks up every IEntityTypeConfiguration<T> in Data/Configurations (all members).
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Safety rule for the whole team: deleting a Module or Topic must never silently cascade-delete
        // questions, exercises or attempts that reference it. Referenced rows block the delete instead.
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            var principal = foreignKey.PrincipalEntityType.ClrType;
            if (principal == typeof(Topic) || principal == typeof(Module))
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}