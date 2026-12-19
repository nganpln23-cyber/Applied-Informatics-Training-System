using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

// Practice sets ("Đề luyện tập") built from the practical bank and assigned to classes (B4, B6).

public class PracticeSetConfiguration : IEntityTypeConfiguration<PracticeSet>
{
    public void Configure(EntityTypeBuilder<PracticeSet> builder)
    {
        builder.ToTable("PracticeSets");
        builder.Property(s => s.Title).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Description).HasMaxLength(2000);
        builder.HasOne(s => s.CreatedBy).WithMany().HasForeignKey(s => s.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => new { s.CreatedById, s.CreatedAt });
    }
}

public class PracticeSetItemConfiguration : IEntityTypeConfiguration<PracticeSetItem>
{
    public void Configure(EntityTypeBuilder<PracticeSetItem> builder)
    {
        builder.ToTable("PracticeSetItems");
        builder.HasKey(i => new { i.PracticeSetId, i.PracticalExerciseId });
        builder.HasOne(i => i.PracticeSet).WithMany(s => s.Items).HasForeignKey(i => i.PracticeSetId).OnDelete(DeleteBehavior.Cascade);
        // An exercise used in a practice set cannot be deleted from the bank.
        builder.HasOne(i => i.PracticalExercise).WithMany().HasForeignKey(i => i.PracticalExerciseId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PracticeAssignmentConfiguration : IEntityTypeConfiguration<PracticeAssignment>
{
    public void Configure(EntityTypeBuilder<PracticeAssignment> builder)
    {
        builder.ToTable("PracticeAssignments", t =>
        {
            t.HasCheckConstraint("CK_PracticeAssignments_Due", "[DueAt] IS NULL OR [DueAt] > [OpenAt]");
            t.HasCheckConstraint("CK_PracticeAssignments_SolutionDate", "[SolutionMode] <> 3 OR [SolutionOpenAt] IS NOT NULL");
        });
        builder.HasOne(a => a.PracticeSet).WithMany(s => s.Assignments).HasForeignKey(a => a.PracticeSetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Class).WithMany().HasForeignKey(a => a.ClassId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.PracticeSetId, a.ClassId }).IsUnique();
        builder.HasIndex(a => a.ClassId);
    }
}
