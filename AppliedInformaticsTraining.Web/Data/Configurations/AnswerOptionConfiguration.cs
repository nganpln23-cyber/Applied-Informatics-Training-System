using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

public class AnswerOptionConfiguration : IEntityTypeConfiguration<AnswerOption>
{
    public void Configure(EntityTypeBuilder<AnswerOption> builder)
    {
        builder.ToTable("AnswerOptions");
        builder.HasKey(o => o.OptionId);

        builder.Property(o => o.Content)
            .IsRequired()
            .HasMaxLength(1000);

        builder.HasOne(o => o.Question)
            .WithMany(q => q.AnswerOptions)
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(o => new { o.QuestionId, o.DisplayOrder });
    }
}