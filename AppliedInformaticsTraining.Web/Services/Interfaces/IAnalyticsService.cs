using AppliedInformaticsTraining.Web.ViewModels.Analytics;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Class / instructor analytics built from the learning-activity history (Member 5).</summary>
public interface IAnalyticsService
{
    Task<AnalyticsViewModel> GetAnalyticsAsync(AnalyticsFilter filter, CancellationToken ct = default);

    /// <summary>CSV export of one report: "topics", "questions" or "learners".</summary>
    Task<(string FileName, byte[] Content)> ExportCsvAsync(AnalyticsFilter filter, string report,
        CancellationToken ct = default);
}
