using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("Questions");
        builder.HasKey(q => q.QuestionId);

        builder.Property(q => q.Content)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(q => q.Explanation)
            .HasMaxLength(2000);

        builder.Property(q => q.ImagePath)
            .HasMaxLength(500);

        builder.Property(q => q.CreatedById)
            .IsRequired()
            .HasMaxLength(450);

        // Topic FK uses Restrict in ApplicationDbContext; keep explicit relationship here.
        builder.HasOne(q => q.Topic)
            .WithMany()
            .HasForeignKey(q => q.TopicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(q => q.CreatedBy)
            .WithMany()
            .HasForeignKey(q => q.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(q => new { q.TopicId, q.Difficulty, q.IsPublished });
    }
}