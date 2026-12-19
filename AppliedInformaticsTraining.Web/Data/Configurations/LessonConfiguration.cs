using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

public class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> builder)
    {
        builder.ToTable("Lessons");
        builder.HasOne(l => l.Topic).WithMany().HasForeignKey(l => l.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.CreatedBy).WithMany().HasForeignKey(l => l.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(l => new { l.TopicId, l.DisplayOrder });
    }
}

public class LessonSlideConfiguration : IEntityTypeConfiguration<LessonSlide>
{
    public void Configure(EntityTypeBuilder<LessonSlide> builder)
    {
        builder.ToTable("LessonSlides");
        builder.HasOne(s => s.Lesson).WithMany(l => l.Slides).HasForeignKey(s => s.LessonId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => new { s.LessonId, s.DisplayOrder });
    }
}

public class LessonProgressConfiguration : IEntityTypeConfiguration<LessonProgress>
{
    public void Configure(EntityTypeBuilder<LessonProgress> builder)
    {
        builder.ToTable("LessonProgress");
        builder.HasKey(p => new { p.LessonId, p.LearnerId });
        builder.HasOne(p => p.Lesson).WithMany().HasForeignKey(p => p.LessonId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(p => p.Learner).WithMany().HasForeignKey(p => p.LearnerId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_LessonProgress_LastSlide", "[LastSlide] >= 0"));
    }
}
