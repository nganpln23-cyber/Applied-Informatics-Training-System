using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppliedInformaticsTraining.Web.Data.Configurations;

// Member 3: practice mode, exams, attempts and automatic grading.

public class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.ToTable("Exams");
        builder.HasKey(e => e.ExamId);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.PassScore).HasPrecision(5, 2);
        builder.Property(e => e.CreatedById).IsRequired().HasMaxLength(450);

        builder.HasOne(e => e.CreatedBy).WithMany().HasForeignKey(e => e.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Rules).WithOne(r => r.Exam!).HasForeignKey(r => r.ExamId).OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Exams_Duration", "[DurationMinutes] BETWEEN 1 AND 240");
            // 0 is allowed for an exam an Admin assigned to an instructor that has no content yet (always a draft).
            t.HasCheckConstraint("CK_Exams_QuestionCount", "[QuestionCount] BETWEEN 0 AND 200");
            t.HasCheckConstraint("CK_Exams_PassScore", "[PassScore] BETWEEN 0 AND 100");
            t.HasCheckConstraint("CK_Exams_MaxAttempts", "[MaxAttempts] IS NULL OR [MaxAttempts] >= 1");
        });

        builder.HasIndex(e => new { e.IsPublished, e.Title });

        // Approval workflow (B5)
        builder.Property(e => e.AssignedToId).HasMaxLength(450);
        builder.Property(e => e.AssignedById).HasMaxLength(450);
        builder.Property(e => e.ReviewerId).HasMaxLength(450);
        builder.Property(e => e.ReviewedById).HasMaxLength(450);
        builder.Property(e => e.PublishedById).HasMaxLength(450);
        builder.Property(e => e.AssignmentNote).HasMaxLength(1000);
        builder.Property(e => e.RejectReason).HasMaxLength(1000);
        builder.Property(e => e.AttachmentPath).HasMaxLength(300);
        builder.Property(e => e.AttachmentName).HasMaxLength(255);
        builder.HasOne(e => e.AssignedTo).WithMany().HasForeignKey(e => e.AssignedToId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Reviewer).WithMany().HasForeignKey(e => e.ReviewerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.ReviewedBy).WithMany().HasForeignKey(e => e.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ReviewerId);
        builder.HasIndex(e => e.AssignedToId);
        builder.ToTable(t => t.HasCheckConstraint("CK_Exams_PublishedStatus", "[IsPublished] = 0 OR [Status] = 4"));
    }
}

public class ExamQuestionConfiguration : IEntityTypeConfiguration<ExamQuestion>
{
    public void Configure(EntityTypeBuilder<ExamQuestion> builder)
    {
        builder.ToTable("ExamQuestions");
        builder.HasKey(q => new { q.ExamId, q.QuestionId });
        builder.HasOne(q => q.Exam).WithMany(e => e.Questions).HasForeignKey(q => q.ExamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(q => q.Question).WithMany().HasForeignKey(q => q.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ExamClassConfiguration : IEntityTypeConfiguration<ExamClass>
{
    public void Configure(EntityTypeBuilder<ExamClass> builder)
    {
        builder.ToTable("ExamClasses");
        builder.HasKey(c => new { c.ExamId, c.ClassId });
        builder.Property(c => c.AssignedById).IsRequired().HasMaxLength(450);
        builder.HasOne(c => c.Exam).WithMany(e => e.Classes).HasForeignKey(c => c.ExamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.Class).WithMany().HasForeignKey(c => c.ClassId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => c.ClassId);
    }
}

public class ExamReviewHistoryConfiguration : IEntityTypeConfiguration<ExamReviewHistory>
{
    public void Configure(EntityTypeBuilder<ExamReviewHistory> builder)
    {
        builder.ToTable("ExamReviewHistory");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.ActorId).IsRequired().HasMaxLength(450);
        builder.Property(h => h.TargetUserId).HasMaxLength(450);
        builder.Property(h => h.Note).HasMaxLength(1000);
        builder.HasOne(h => h.Exam).WithMany(e => e.History).HasForeignKey(h => h.ExamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(h => h.Actor).WithMany().HasForeignKey(h => h.ActorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(h => h.TargetUser).WithMany().HasForeignKey(h => h.TargetUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(h => new { h.ExamId, h.At });
    }
}

public class ExamTopicRuleConfiguration : IEntityTypeConfiguration<ExamTopicRule>
{
    public void Configure(EntityTypeBuilder<ExamTopicRule> builder)
    {
        builder.ToTable("ExamTopicRules");
        builder.HasKey(r => r.RuleId);
        builder.HasOne(r => r.Topic).WithMany().HasForeignKey(r => r.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_ExamTopicRules_Count", "[QuestionCount] BETWEEN 1 AND 200"));
    }
}

public class ExamAttemptConfiguration : IEntityTypeConfiguration<ExamAttempt>
{
    public void Configure(EntityTypeBuilder<ExamAttempt> builder)
    {
        builder.ToTable("ExamAttempts");
        builder.HasKey(a => a.AttemptId);
        builder.Property(a => a.LearnerId).IsRequired().HasMaxLength(450);
        builder.Property(a => a.Score).HasPrecision(5, 2);
        builder.Property(a => a.PassScore).HasPrecision(5, 2);
        builder.Ignore(a => a.DurationSeconds);

        // History is kept: an exam with attempts cannot be deleted (the service unpublishes it instead).
        builder.HasOne(a => a.Exam).WithMany(e => e.Attempts).HasForeignKey(a => a.ExamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Learner).WithMany().HasForeignKey(a => a.LearnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(a => a.Questions).WithOne(q => q.Attempt!).HasForeignKey(q => q.AttemptId).OnDelete(DeleteBehavior.Cascade);

        // At most ONE active attempt per learner and exam, enforced by the database (TC-07: simultaneous starts).
        builder.HasIndex(a => new { a.ExamId, a.LearnerId })
            .IsUnique()
            .HasFilter("[Status] = 1")
            .HasDatabaseName("UX_ExamAttempts_OneActivePerLearner");

        builder.HasIndex(a => new { a.LearnerId, a.StartedAt });
        builder.HasIndex(a => new { a.Status, a.ExpiresAt });

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ExamAttempts_Score", "[Score] IS NULL OR [Score] BETWEEN 0 AND 100");
            t.HasCheckConstraint("CK_ExamAttempts_Expiry", "[ExpiresAt] > [StartedAt]");
        });
    }
}

public class AttemptQuestionConfiguration : IEntityTypeConfiguration<AttemptQuestion>
{
    public void Configure(EntityTypeBuilder<AttemptQuestion> builder)
    {
        builder.ToTable("AttemptQuestions");
        builder.HasKey(q => q.AttemptQuestionId);
        builder.Property(q => q.Content).IsRequired().HasMaxLength(2000);
        builder.Property(q => q.Explanation).HasMaxLength(2000);
        builder.Property(q => q.ImagePath).HasMaxLength(500);

        builder.HasOne(q => q.Question).WithMany().HasForeignKey(q => q.QuestionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(q => q.Options).WithOne(o => o.AttemptQuestion!).HasForeignKey(o => o.AttemptQuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(q => q.Answers).WithOne(a => a.AttemptQuestion!).HasForeignKey(a => a.AttemptQuestionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(q => new { q.AttemptId, q.DisplayOrder }).IsUnique();
        builder.HasIndex(q => new { q.AttemptId, q.QuestionId }).IsUnique();
    }
}

public class AttemptQuestionOptionConfiguration : IEntityTypeConfiguration<AttemptQuestionOption>
{
    public void Configure(EntityTypeBuilder<AttemptQuestionOption> builder)
    {
        builder.ToTable("AttemptQuestionOptions");
        builder.HasKey(o => o.AttemptQuestionOptionId);
        builder.Property(o => o.Content).IsRequired().HasMaxLength(1000);
        builder.HasIndex(o => new { o.AttemptQuestionId, o.DisplayOrder }).IsUnique();
    }
}

public class AttemptAnswerConfiguration : IEntityTypeConfiguration<AttemptAnswer>
{
    public void Configure(EntityTypeBuilder<AttemptAnswer> builder)
    {
        builder.ToTable("AttemptAnswers");
        builder.HasKey(a => a.AttemptAnswerId);

        // NoAction here (SQL Server forbids a second cascade path); the row is removed through AttemptQuestion.
        builder.HasOne(a => a.Option).WithMany().HasForeignKey(a => a.AttemptQuestionOptionId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(a => new { a.AttemptQuestionId, a.AttemptQuestionOptionId }).IsUnique();
    }
}
