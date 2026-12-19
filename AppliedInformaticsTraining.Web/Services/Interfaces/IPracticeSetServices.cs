using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.PracticeSets;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// Shared practical bank (Word / Excel / PowerPoint) and practice sets built from it (B3, B4, B6).
/// Every instructor can browse the bank and every set; a set is edited by its creator or an Admin; an instructor
/// assigns sets only to classes they teach, an Admin to any class.
/// </summary>
public interface IPracticeSetService
{
    Task<BankIndexViewModel> GetBankAsync(BankFilter filter, CancellationToken ct = default);

    Task<PaginatedList<PracticeSetListItem>> SearchAsync(PracticeSetFilter filter, string userId, bool isAdmin, CancellationToken ct = default);

    Task<PracticeSetFormViewModel> NewFormAsync(CancellationToken ct = default);

    Task<PracticeSetFormViewModel?> GetFormAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);

    Task FillLookupsAsync(PracticeSetFormViewModel form, CancellationToken ct = default);

    Task<(OperationResult Result, int Id)> CreateAsync(PracticeSetFormViewModel form, string userId, CancellationToken ct = default);

    Task<OperationResult> UpdateAsync(int id, PracticeSetFormViewModel form, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);

    Task<PracticeSetDetailsViewModel?> GetDetailsAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);

    /// <summary>Assigns the set to a class, or updates the dates / solution rule when it is already assigned there.</summary>
    Task<OperationResult> AssignAsync(int setId, PracticeAssignInput input, string userId, bool isAdmin, CancellationToken ct = default);

    Task<OperationResult> RemoveAssignmentAsync(int assignmentId, string userId, bool isAdmin, CancellationToken ct = default);

    Task<AssignmentProgressViewModel?> GetProgressAsync(int assignmentId, string userId, bool isAdmin, CancellationToken ct = default);
}

/// <summary>Learner access to practical exercises through the practice sets assigned to their classes.</summary>
public interface IPracticalAccessService
{
    Task<IReadOnlyList<LearnerAssignmentViewModel>> GetLearnerAssignmentsAsync(string learnerId, CancellationToken ct = default);

    Task<ExerciseAccess> GetExerciseAccessAsync(int exerciseId, string learnerId, CancellationToken ct = default);

    /// <summary>
    /// True when the instructor may grade this learner's work on this exercise: they created the exercise, or they teach
    /// a class the learner is in and a practice set with the exercise is assigned to that class.
    /// </summary>
    Task<bool> CanGradeAsync(int exerciseId, string learnerId, string instructorId, CancellationToken ct = default);
}
