using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<PracticalExercise> PracticalExercises => Set<PracticalExercise>();
    public DbSet<GradingChecklist> GradingChecklists => Set<GradingChecklist>();
    public DbSet<PracticalSubmission> PracticalSubmissions => Set<PracticalSubmission>();
    public DbSet<SubmissionChecklistScore> SubmissionChecklistScores => Set<SubmissionChecklistScore>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}