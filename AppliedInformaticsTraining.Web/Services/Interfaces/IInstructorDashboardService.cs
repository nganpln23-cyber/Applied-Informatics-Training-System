using AppliedInformaticsTraining.Web.ViewModels.Dashboard;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Numbers of the instructor home page, limited to the instructor's own classes and content.</summary>
public interface IInstructorDashboardService
{
    Task<InstructorDashboardViewModel> GetAsync(string instructorId, CancellationToken ct = default);
}
