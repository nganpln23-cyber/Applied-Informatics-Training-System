using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

public class SubmissionChecklistScoreConfiguration : IEntityTypeConfiguration<SubmissionChecklistScore>
{
    public void Configure(EntityTypeBuilder<SubmissionChecklistScore> builder)
    {
        builder.HasOne(s => s.GradingChecklist)
               .WithMany()
               .HasForeignKey(s => s.GradingChecklistId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}