using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

public class CourseClassConfiguration : IEntityTypeConfiguration<CourseClass>
{
    public void Configure(EntityTypeBuilder<CourseClass> builder)
    {
        builder.ToTable("Classes");
        builder.HasKey(c => c.ClassId);
        builder.Property(c => c.Code).IsRequired().HasMaxLength(20);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(200);
        builder.Property(c => c.StartDate).HasColumnType("date");
        builder.Property(c => c.EndDate).HasColumnType("date");
        builder.Property(c => c.LockReason).HasMaxLength(500);
        builder.HasIndex(c => c.Code).IsUnique();
        builder.HasIndex(c => c.InstructorId);

        builder.HasOne(c => c.Module).WithMany().HasForeignKey(c => c.ModuleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Instructor).WithMany().HasForeignKey(c => c.InstructorId).OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t => t.HasCheckConstraint("CK_Classes_Dates", "[EndDate] >= [StartDate]"));
    }
}

public class ClassEnrollmentConfiguration : IEntityTypeConfiguration<ClassEnrollment>
{
    public void Configure(EntityTypeBuilder<ClassEnrollment> builder)
    {
        builder.HasKey(e => e.EnrollmentId);
        builder.Property(e => e.LockReason).HasMaxLength(500);
        builder.Property(e => e.DeleteReason).HasMaxLength(500);

        builder.HasOne(e => e.Class).WithMany(c => c.Enrollments).HasForeignKey(e => e.ClassId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Learner).WithMany().HasForeignKey(e => e.LearnerId).OnDelete(DeleteBehavior.Restrict);

        // A learner is enrolled at most once per class; a soft-deleted row does not block adding them again.
        builder.HasIndex(e => new { e.ClassId, e.LearnerId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(e => e.LearnerId);
    }
}

public class ClassSessionConfiguration : IEntityTypeConfiguration<ClassSession>
{
    public void Configure(EntityTypeBuilder<ClassSession> builder)
    {
        builder.HasKey(s => s.SessionId);
        builder.Property(s => s.Date).HasColumnType("date");
        builder.Property(s => s.Room).HasMaxLength(50);
        builder.Property(s => s.Content).HasMaxLength(200);

        builder.HasOne(s => s.Class).WithMany(c => c.Sessions).HasForeignKey(s => s.ClassId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => new { s.ClassId, s.SessionNumber }).IsUnique();
    }
}

public class EnrollmentRemovalRequestConfiguration : IEntityTypeConfiguration<EnrollmentRemovalRequest>
{
    public void Configure(EntityTypeBuilder<EnrollmentRemovalRequest> builder)
    {
        builder.HasKey(r => r.RequestId);
        builder.Property(r => r.Reason).IsRequired().HasMaxLength(500);
        builder.Property(r => r.ReviewNote).HasMaxLength(500);

        builder.HasOne(r => r.Enrollment).WithMany().HasForeignKey(r => r.EnrollmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.RequestedBy).WithMany().HasForeignKey(r => r.RequestedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.ReviewedBy).WithMany().HasForeignKey(r => r.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => r.Status);
    }
}
