using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>
/// Grades exam attempts whose time ran out while the learner was away (closed tab, lost connection), so results,
/// progress and analytics do not wait for the learner to come back. Member 3.
/// </summary>
public class ExamExpiryBackgroundService(
    IServiceScopeFactory scopes,
    IOptions<ExamOptions> options,
    ILogger<ExamExpiryBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Clamp(options.Value.ExpiryCheckSeconds, 10, 3600));
        using var timer = new PeriodicTimer(interval);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var exams = scope.ServiceProvider.GetRequiredService<IExaminationService>();
                var graded = await exams.AutoSubmitExpiredAsync(stoppingToken)
                             + await scope.ServiceProvider.GetRequiredService<IOfficeExamService>().SubmitExpiredAsync(stoppingToken);
                if (graded > 0)
                {
                    logger.LogInformation("Auto-submitted {Count} expired exam attempt(s).", graded);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // e.g. the database is not migrated yet - try again on the next tick.
                logger.LogWarning(ex, "Exam expiry check failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
