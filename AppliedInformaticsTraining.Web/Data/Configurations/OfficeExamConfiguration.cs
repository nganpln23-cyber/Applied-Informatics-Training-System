using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

public class OfficeExamAttemptConfiguration : IEntityTypeConfiguration<OfficeExamAttempt>
{
    public void Configure(EntityTypeBuilder<OfficeExamAttempt> builder)
    {
        builder.ToTable("OfficeExamAttempts");
        builder.HasOne(a => a.Learner).WithMany().HasForeignKey(a => a.LearnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(a => a.Files).WithOne(f => f.Attempt!).HasForeignKey(f => f.AttemptId).OnDelete(DeleteBehavior.Cascade);
        // At most one running attempt per learner and exam, even with two clicks at the same moment.
        builder.HasIndex(a => new { a.LearnerId, a.ExamKey }).IsUnique().HasFilter("[SubmittedAt] IS NULL").HasDatabaseName("UX_OfficeExamAttempts_Running");
        builder.HasIndex(a => new { a.SubmittedAt, a.DeadlineAt });
    }
}

public class OfficeExamFileConfiguration : IEntityTypeConfiguration<OfficeExamFile>
{
    public void Configure(EntityTypeBuilder<OfficeExamFile> builder)
    {
        builder.ToTable("OfficeExamFiles");
        builder.HasIndex(f => new { f.AttemptId, f.ProjectNumber }).IsUnique();
    }
}
