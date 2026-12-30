using AppliedInformaticsTraining.Web.ViewModels.Classes;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Personal timetable: classes a learner is enrolled in, or classes an instructor teaches.</summary>
public interface ITimetableService
{
    /// <param name="week">Any day of the wanted week; null = this week.</param>
    /// <param name="classId">Only this class. Ignored when it is not one of the user's classes.</param>
    /// <param name="singleClass">Page of one class: without a chosen week, open the week of its next (or last) session.</param>
    Task<TimetableViewModel> GetAsync(string userId, bool isInstructor, DateTime? week, int? classId, bool list,
        bool singleClass = false, CancellationToken ct = default);
}
