using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.Lessons;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Theory lessons (slides): authoring by instructors / admins, reading by learners of the topic's classes.</summary>
public interface ILessonService
{
    Task<LessonIndexViewModel> SearchAsync(LessonFilter filter, string userId, bool isAdmin, CancellationToken ct = default);
    Task<LessonFormViewModel> NewFormAsync(int? topicId, CancellationToken ct = default);
    Task<LessonFormViewModel?> GetFormAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);
    Task FillLookupsAsync(LessonFormViewModel form, CancellationToken ct = default);
    Task<(OperationResult Result, int Id)> SaveAsync(LessonFormViewModel form, string userId, bool isAdmin, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);
    Task<LessonReaderViewModel?> GetPreviewAsync(int id, int slide, string userId, bool isAdmin, CancellationToken ct = default);

    Task<LessonCatalogViewModel> GetCatalogAsync(string learnerId, CancellationToken ct = default);
    /// <summary>Null when the lesson is not published or not part of the learner's classes. Records progress.</summary>
    Task<LessonReaderViewModel?> ReadAsync(int id, int slide, string learnerId, CancellationToken ct = default);
    Task<bool> CompleteAsync(int id, string learnerId, CancellationToken ct = default);
}
