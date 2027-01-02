using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.Study;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Points, badges and the class leaderboard (A06). Everything is computed from stored results, so it cannot drift.</summary>
public interface IAchievementService
{
    Task<AchievementsViewModel> GetAsync(string learnerId, CancellationToken ct = default);
}

/// <summary>Study plan generated from the date of the exam a learner aims for, and the reminders (A06).</summary>
public interface IStudyPlanService
{
    Task<StudyPlanViewModel> GetAsync(string learnerId, CancellationToken ct = default);

    /// <summary>Replaces the current plan. Returns the number of topics that did not fit before the exam.</summary>
    Task<(OperationResult Result, int LeftOut)> CreateAsync(StudyPlanFormViewModel form, string learnerId, CancellationToken ct = default);

    Task<bool> ToggleAsync(int itemId, string learnerId, CancellationToken ct = default);

    Task DeleteAsync(string learnerId, CancellationToken ct = default);

    Task<IReadOnlyList<ReminderViewModel>> GetRemindersAsync(string learnerId, CancellationToken ct = default);
}
