using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.Admin;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

public interface IUserManagementService
{
    Task<PaginatedList<UserListItemViewModel>> SearchAsync(UserFilter filter, int pageSize = 10);
    Task<List<UserListItemViewModel>> GetRecentAsync(int count);
    Task<UserStats> GetStatsAsync();
    Task<UserEditViewModel?> GetForEditAsync(string id);
    Task<OperationResult> CreateAsync(UserCreateViewModel model);
    Task<OperationResult> UpdateAsync(UserEditViewModel model, string currentAdminId);
    Task<OperationResult> SetActiveAsync(string id, bool active, string currentAdminId);
    Task<OperationResult> UnlockAsync(string id);
    Task<OperationResult> ResetPasswordAsync(AdminResetPasswordViewModel model);
}