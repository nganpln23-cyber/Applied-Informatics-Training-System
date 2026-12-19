using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

public class StudyGameConfiguration : IEntityTypeConfiguration<StudyGame>
{
    public void Configure(EntityTypeBuilder<StudyGame> builder)
    {
        builder.ToTable("StudyGames");
        builder.HasOne(g => g.Topic).WithMany().HasForeignKey(g => g.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.CreatedBy).WithMany().HasForeignKey(g => g.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(g => new { g.TopicId, g.Type });
    }
}

public class StudyGameItemConfiguration : IEntityTypeConfiguration<StudyGameItem>
{
    public void Configure(EntityTypeBuilder<StudyGameItem> builder)
    {
        builder.ToTable("StudyGameItems");
        builder.HasOne(i => i.Game).WithMany(g => g.Items).HasForeignKey(i => i.GameId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(i => new { i.GameId, i.DisplayOrder });
    }
}

public class StudyGamePlayConfiguration : IEntityTypeConfiguration<StudyGamePlay>
{
    public void Configure(EntityTypeBuilder<StudyGamePlay> builder)
    {
        builder.ToTable("StudyGamePlays");
        builder.HasOne(p => p.Game).WithMany().HasForeignKey(p => p.GameId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(p => p.Learner).WithMany().HasForeignKey(p => p.LearnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => new { p.GameId, p.LearnerId });
        builder.ToTable(t => t.HasCheckConstraint("CK_StudyGamePlays_Score", "[Correct] >= 0 AND [Correct] <= [Total]"));
    }
}

public class QuickQuizRunConfiguration : IEntityTypeConfiguration<QuickQuizRun>
{
    public void Configure(EntityTypeBuilder<QuickQuizRun> builder)
    {
        builder.ToTable("QuickQuizRuns");
        builder.HasOne(r => r.Topic).WithMany().HasForeignKey(r => r.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Learner).WithMany().HasForeignKey(r => r.LearnerId).OnDelete(DeleteBehavior.Restrict);
        // Leaderboard: best submitted run per learner of a topic.
        builder.HasIndex(r => new { r.TopicId, r.SubmittedAt, r.Score });
        builder.HasIndex(r => new { r.LearnerId, r.StartedAt });
        builder.ToTable(t => t.HasCheckConstraint("CK_QuickQuizRuns_Score", "[Correct] >= 0 AND [Correct] <= [Total] AND [Score] >= 0"));
    }
}
