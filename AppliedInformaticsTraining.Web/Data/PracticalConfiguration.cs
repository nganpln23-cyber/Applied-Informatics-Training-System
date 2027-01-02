using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

// Member 4: practical exercises, grading checklists and submissions.
// Integration: real foreign keys to Topic (Member 1) and ApplicationUser, and learner work is never cascade-deleted.

public class PracticalExerciseConfiguration : IEntityTypeConfiguration<PracticalExercise>
{
    public void Configure(EntityTypeBuilder<PracticalExercise> builder)
    {
        builder.HasOne(e => e.Topic).WithMany().HasForeignKey(e => e.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Checklists).WithOne(c => c.PracticalExercise).HasForeignKey(c => c.PracticalExerciseId)
            .OnDelete(DeleteBehavior.Cascade);
        // An exercise with submissions cannot be deleted (the controller shows a message instead).
        builder.HasMany(e => e.Submissions).WithOne(s => s.PracticalExercise).HasForeignKey(s => s.PracticalExerciseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.CreatedById, e.CreatedAt });
        builder.HasIndex(e => new { e.OfficeApp, e.TopicId });
        builder.Property(e => e.SolutionNote).HasMaxLength(4000);
        builder.ToTable(t => t.HasCheckConstraint("CK_PracticalExercises_MaxScore", "[MaxScore] > 0"));
        builder.ToTable(t => t.HasCheckConstraint("CK_PracticalExercises_TimeLimit", "[TimeLimitMinutes] IS NULL OR [TimeLimitMinutes] BETWEEN 1 AND 600"));
    }
}

public class PracticalStartConfiguration : IEntityTypeConfiguration<PracticalStart>
{
    public void Configure(EntityTypeBuilder<PracticalStart> builder)
    {
        builder.HasOne(s => s.PracticalExercise).WithMany().HasForeignKey(s => s.PracticalExerciseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(s => s.Learner).WithMany().HasForeignKey(s => s.LearnerId).OnDelete(DeleteBehavior.Restrict);
        // One start per learner: reloading the page or pressing the button twice never gives more time.
        builder.HasIndex(s => new { s.PracticalExerciseId, s.LearnerId }).IsUnique();
    }
}

public class GradingChecklistConfiguration : IEntityTypeConfiguration<GradingChecklist>
{
    public void Configure(EntityTypeBuilder<GradingChecklist> builder)
    {
        builder.ToTable(t => t.HasCheckConstraint("CK_GradingChecklists_Points", "[Points] >= 0"));
    }
}

public class PracticalSubmissionConfiguration : IEntityTypeConfiguration<PracticalSubmission>
{
    public void Configure(EntityTypeBuilder<PracticalSubmission> builder)
    {
        builder.HasOne(s => s.Learner).WithMany().HasForeignKey(s => s.LearnerId).OnDelete(DeleteBehavior.Restrict);
        // One submission per learner and exercise (a resubmission replaces the file).
        builder.HasIndex(s => new { s.PracticalExerciseId, s.LearnerId }).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_PracticalSubmissions_TotalScore", "[TotalScore] IS NULL OR [TotalScore] >= 0"));
        builder.ToTable(t => t.HasCheckConstraint("CK_PracticalSubmissions_HasAnswer", "[FilePath] IS NOT NULL OR [OnlineContent] IS NOT NULL OR [SheetContent] IS NOT NULL"));
    }
}

public class SubmissionChecklistScoreConfiguration : IEntityTypeConfiguration<SubmissionChecklistScore>
{
    public void Configure(EntityTypeBuilder<SubmissionChecklistScore> builder)
    {
        builder.HasOne(s => s.GradingChecklist)
               .WithMany()
               .HasForeignKey(s => s.GradingChecklistId)
               .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => new { s.PracticalSubmissionId, s.GradingChecklistId }).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_SubmissionChecklistScores_Points", "[EarnedPoints] >= 0"));
    }
}
