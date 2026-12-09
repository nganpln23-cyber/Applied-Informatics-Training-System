using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

public interface IModuleService
{
    Task<PaginatedList<ModuleListItemViewModel>> SearchAsync(ModuleFilter filter, int pageSize = 10);
    Task<ModuleFormViewModel?> GetFormAsync(int id);
    Task<ModuleDetailsViewModel?> GetDetailsAsync(int id);
    Task<OperationResult> CreateAsync(ModuleFormViewModel model);
    Task<OperationResult> UpdateAsync(ModuleFormViewModel model);
    Task<OperationResult> SetActiveAsync(int id, bool active);
    Task<OperationResult> DeleteAsync(int id);
    Task<CatalogStats> GetStatsAsync();
}

public interface ITopicService
{
    Task<PaginatedList<TopicListItemViewModel>> SearchAsync(TopicFilter filter, int pageSize = 10);
    Task<TopicFormViewModel?> GetFormAsync(int id);
    Task<OperationResult> CreateAsync(TopicFormViewModel model);
    Task<OperationResult> UpdateAsync(TopicFormViewModel model);
    Task<OperationResult> SetActiveAsync(int id, bool active);
    Task<OperationResult> DeleteAsync(int id);

    /// <summary>Module drop-down items (all modules, ordered by name).</summary>
    Task<List<SelectListItem>> GetModuleOptionsAsync();
}