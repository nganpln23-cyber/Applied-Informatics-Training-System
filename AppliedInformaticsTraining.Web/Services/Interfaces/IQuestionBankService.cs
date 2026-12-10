using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.ViewModels.Questions;
using AppliedInformaticsTraining.Web.Helpers;
namespace AppliedInformaticsTraining.Web.Services.Interfaces;



public interface IQuestionBankService
{
    Task<PagedResultVm<QuestionListItemVm>> GetPagedQuestionsAsync(
        QuestionFilterVm filter,
        string? currentUserId = null,
        bool onlyOwnedByUser = false,
        CancellationToken cancellationToken = default);

    Task<QuestionFormVm?> GetForEditAsync(
        int questionId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<OperationResult> CreateAsync(
        QuestionFormVm model,
        string createdById,
        CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateAsync(
        QuestionFormVm model,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<OperationResult> TogglePublishAsync(
        int questionId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<OperationResult> DeleteAsync(
        int questionId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}