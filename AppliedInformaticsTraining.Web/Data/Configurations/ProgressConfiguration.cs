using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

// Member 5: progress, adaptive practice and AI usage tables.
// History tables reference users/questions with Restrict so that deleting content never silently erases learner history.

public class LearningActivityConfiguration : IEntityTypeConfiguration<LearningActivity>
{
    public void Configure(EntityTypeBuilder<LearningActivity> builder)
    {
        builder.ToTable("LearningActivities");
        builder.HasKey(a => a.LearningActivityId);
        builder.Property(a => a.LearnerId).IsRequired().HasMaxLength(450);
        builder.Property(a => a.Score).HasPrecision(8, 2);
        builder.Property(a => a.MaxScore).HasPrecision(8, 2);

        builder.HasOne(a => a.Learner).WithMany().HasForeignKey(a => a.LearnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Topic).WithMany().HasForeignKey(a => a.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Question).WithMany().HasForeignKey(a => a.QuestionId).OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_LearningActivities_Duration", "[DurationSeconds] IS NULL OR [DurationSeconds] >= 0");
            t.HasCheckConstraint("CK_LearningActivities_Score",
                "[Score] IS NULL OR ([Score] >= 0 AND [MaxScore] > 0 AND [Score] <= [MaxScore])");
        });

        builder.HasIndex(a => new { a.LearnerId, a.TopicId, a.OccurredAt });
        builder.HasIndex(a => new { a.LearnerId, a.QuestionId });
        builder.HasIndex(a => a.OccurredAt);
    }
}

public class LearnerTopicProgressConfiguration : IEntityTypeConfiguration<LearnerTopicProgress>
{
    public void Configure(EntityTypeBuilder<LearnerTopicProgress> builder)
    {
        builder.ToTable("LearnerTopicProgress");
        builder.HasKey(p => p.ProgressId);
        builder.Property(p => p.LearnerId).IsRequired().HasMaxLength(450);

        builder.HasOne(p => p.Learner).WithMany().HasForeignKey(p => p.LearnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Topic).WithMany().HasForeignKey(p => p.TopicId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.LearnerId, p.TopicId }).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_LearnerTopicProgress_Accuracy",
            "[Accuracy] BETWEEN 0 AND 100 AND [RecentAccuracy] BETWEEN 0 AND 100"));
    }
}

public class ReviewItemConfiguration : IEntityTypeConfiguration<ReviewItem>
{
    public void Configure(EntityTypeBuilder<ReviewItem> builder)
    {
        builder.ToTable("ReviewItems");
        builder.HasKey(r => r.ReviewItemId);
        builder.Property(r => r.LearnerId).IsRequired().HasMaxLength(450);

        builder.HasOne(r => r.Learner).WithMany().HasForeignKey(r => r.LearnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Question).WithMany().HasForeignKey(r => r.QuestionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => new { r.LearnerId, r.QuestionId }).IsUnique();
        builder.HasIndex(r => new { r.LearnerId, r.IsMastered, r.DueAt });
    }
}

public class AIUsageLogConfiguration : IEntityTypeConfiguration<AIUsageLog>
{
    public void Configure(EntityTypeBuilder<AIUsageLog> builder)
    {
        builder.ToTable("AIUsageLogs");
        builder.HasKey(l => l.LogId);
        builder.Property(l => l.UserId).IsRequired().HasMaxLength(450);
        builder.Property(l => l.Feature).IsRequired().HasMaxLength(40);
        builder.Property(l => l.Model).HasMaxLength(80);
        builder.Property(l => l.ErrorMessage).HasMaxLength(500);

        builder.HasOne(l => l.User).WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new { l.UserId, l.CreatedAt });
        builder.HasIndex(l => l.CreatedAt);
    }
}
