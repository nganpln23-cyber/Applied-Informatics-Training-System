using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class ModuleService(ApplicationDbContext db, IAuditService audit) : IModuleService
{
    public async Task<PaginatedList<ModuleListItemViewModel>> SearchAsync(ModuleFilter filter, int pageSize = 10)
    {
        IQueryable<Module> query = db.Modules.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(m => m.Name.Contains(s) || (m.Description != null && m.Description.Contains(s)));
        }

        if (filter.Status == "active")
        {
            query = query.Where(m => m.IsActive);
        }
        else if (filter.Status == "inactive")
        {
            query = query.Where(m => !m.IsActive);
        }

        var projected = query.OrderBy(m => m.Name).Select(m => new ModuleListItemViewModel
        {
            ModuleId = m.ModuleId,
            Name = m.Name,
            Description = m.Description,
            IsActive = m.IsActive,
            CreatedAt = m.CreatedAt,
            TopicCount = m.Topics.Count
        });

        return await PaginatedList<ModuleListItemViewModel>.CreateAsync(projected, filter.Page, pageSize);
    }

    public Task<ModuleFormViewModel?> GetFormAsync(int id) =>
        db.Modules.AsNoTracking()
            .Where(m => m.ModuleId == id)
            .Select(m => new ModuleFormViewModel
            {
                ModuleId = m.ModuleId,
                Name = m.Name,
                Description = m.Description,
                IsActive = m.IsActive
            })
            .FirstOrDefaultAsync();

    public async Task<ModuleDetailsViewModel?> GetDetailsAsync(int id)
    {
        var module = await db.Modules.AsNoTracking().FirstOrDefaultAsync(m => m.ModuleId == id);
        if (module is null)
        {
            return null;
        }

        var topics = await db.Topics.AsNoTracking()
            .Where(t => t.ModuleId == id)
            .OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Select(t => new TopicListItemViewModel
            {
                TopicId = t.TopicId,
                ModuleId = t.ModuleId,
                ModuleName = module.Name,
                Name = t.Name,
                Description = t.Description,
                DisplayOrder = t.DisplayOrder,
                IsActive = t.IsActive
            })
            .ToListAsync();

        var today = DateTime.Today;
        var classes = (await db.Classes.AsNoTracking()
                .Where(c => c.ModuleId == id)
                .OrderByDescending(c => c.StartDate).ThenBy(c => c.Code)
                .Select(c => new
                {
                    c.ClassId, c.Code, c.Name, Instructor = c.Instructor != null ? c.Instructor.FullName : "",
                    c.StartDate, c.EndDate, c.LockMode, Learners = c.Enrollments.Count
                })
                .ToListAsync())
            .Select(c => new ModuleClassRow(c.ClassId, c.Code, c.Name, c.Instructor, c.StartDate, c.EndDate, c.Learners,
                ClassLockRules.IsLocked(c.LockMode, c.EndDate, today)))
            .ToList();

        return new ModuleDetailsViewModel
        {
            Classes = classes,
            ModuleId = module.ModuleId,
            Name = module.Name,
            Description = module.Description,
            IsActive = module.IsActive,
            CreatedAt = module.CreatedAt,
            Topics = topics
        };
    }

    public async Task<OperationResult> CreateAsync(ModuleFormViewModel model)
    {
        var name = model.Name.Trim();
        if (await db.Modules.AnyAsync(m => m.Name == name))
        {
            return OperationResult.Fail(nameof(model.Name), "Đã có môn học cùng tên.");
        }

        var module = new Module
        {
            Name = name,
            Description = Clean(model.Description),
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        db.Modules.Add(module);
        if (!await TrySaveAsync())
        {
            return OperationResult.Fail(nameof(model.Name), "Đã có môn học cùng tên.");
        }

        await audit.LogAsync(AuditActions.ModuleCreated, module.Name);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(ModuleFormViewModel model)
    {
        var module = await db.Modules.FirstOrDefaultAsync(m => m.ModuleId == model.ModuleId);
        if (module is null)
        {
            return OperationResult.Fail("Môn học không còn tồn tại.");
        }

        var name = model.Name.Trim();
        if (await db.Modules.AnyAsync(m => m.Name == name && m.ModuleId != model.ModuleId))
        {
            return OperationResult.Fail(nameof(model.Name), "Đã có môn học cùng tên.");
        }

        module.Name = name;
        module.Description = Clean(model.Description);
        module.IsActive = model.IsActive;

        if (!await TrySaveAsync())
        {
            return OperationResult.Fail(nameof(model.Name), "Đã có môn học cùng tên.");
        }

        await audit.LogAsync(AuditActions.ModuleUpdated, module.Name);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SetActiveAsync(int id, bool active)
    {
        var module = await db.Modules.FirstOrDefaultAsync(m => m.ModuleId == id);
        if (module is null)
        {
            return OperationResult.Fail("Môn học không còn tồn tại.");
        }

        module.IsActive = active;
        await db.SaveChangesAsync();
        await audit.LogAsync(AuditActions.ModuleStatusChanged, module.Name, active ? "Activated" : "Deactivated");
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var module = await db.Modules.FirstOrDefaultAsync(m => m.ModuleId == id);
        if (module is null)
        {
            return OperationResult.Fail("Môn học không còn tồn tại.");
        }

        if (await db.Topics.AnyAsync(t => t.ModuleId == id))
        {
            return OperationResult.Fail("Môn học vẫn còn chủ đề. Hãy xoá hoặc chuyển các chủ đề trước, hoặc ngừng kích hoạt môn học.");
        }

        db.Modules.Remove(module);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return OperationResult.Fail("Môn học vẫn đang được dữ liệu khác sử dụng. Hãy ngừng kích hoạt thay vì xoá.");
        }

        await audit.LogAsync(AuditActions.ModuleDeleted, module.Name);
        return OperationResult.Ok();
    }

    public async Task<CatalogStats> GetStatsAsync() => new()
    {
        Modules = await db.Modules.CountAsync(),
        ActiveModules = await db.Modules.CountAsync(m => m.IsActive),
        Topics = await db.Topics.CountAsync(),
        ActiveTopics = await db.Topics.CountAsync(t => t.IsActive)
    };

    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // Unique index violated by a concurrent request.
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public class TopicService(ApplicationDbContext db, IAuditService audit) : ITopicService
{
    public async Task<PaginatedList<TopicListItemViewModel>> SearchAsync(TopicFilter filter, int pageSize = 10)
    {
        IQueryable<Topic> query = db.Topics.AsNoTracking();

        if (filter.ModuleId.HasValue)
        {
            query = query.Where(t => t.ModuleId == filter.ModuleId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(t => t.Name.Contains(s) || (t.Description != null && t.Description.Contains(s)));
        }

        if (filter.Status == "active")
        {
            query = query.Where(t => t.IsActive);
        }
        else if (filter.Status == "inactive")
        {
            query = query.Where(t => !t.IsActive);
        }

        var projected = query
            .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Select(t => new TopicListItemViewModel
            {
                TopicId = t.TopicId,
                ModuleId = t.ModuleId,
                ModuleName = t.Module!.Name,
                Name = t.Name,
                Description = t.Description,
                DisplayOrder = t.DisplayOrder,
                IsActive = t.IsActive
            });

        return await PaginatedList<TopicListItemViewModel>.CreateAsync(projected, filter.Page, pageSize);
    }

    public Task<TopicFormViewModel?> GetFormAsync(int id) =>
        db.Topics.AsNoTracking()
            .Where(t => t.TopicId == id)
            .Select(t => new TopicFormViewModel
            {
                TopicId = t.TopicId,
                ModuleId = t.ModuleId,
                Name = t.Name,
                Description = t.Description,
                DisplayOrder = t.DisplayOrder,
                IsActive = t.IsActive
            })
            .FirstOrDefaultAsync();

    public async Task<OperationResult> CreateAsync(TopicFormViewModel model)
    {
        if (!await db.Modules.AnyAsync(m => m.ModuleId == model.ModuleId))
        {
            return OperationResult.Fail(nameof(model.ModuleId), "Môn học đã chọn không tồn tại.");
        }

        var name = model.Name.Trim();
        if (await db.Topics.AnyAsync(t => t.ModuleId == model.ModuleId && t.Name == name))
        {
            return OperationResult.Fail(nameof(model.Name), "Môn học này đã có chủ đề cùng tên.");
        }

        var topic = new Topic
        {
            ModuleId = model.ModuleId,
            Name = name,
            Description = Clean(model.Description),
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive
        };

        db.Topics.Add(topic);
        if (!await TrySaveAsync())
        {
            return OperationResult.Fail(nameof(model.Name), "Môn học này đã có chủ đề cùng tên.");
        }

        await audit.LogAsync(AuditActions.TopicCreated, topic.Name);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(TopicFormViewModel model)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(t => t.TopicId == model.TopicId);
        if (topic is null)
        {
            return OperationResult.Fail("Chủ đề không còn tồn tại.");
        }

        if (!await db.Modules.AnyAsync(m => m.ModuleId == model.ModuleId))
        {
            return OperationResult.Fail(nameof(model.ModuleId), "Môn học đã chọn không tồn tại.");
        }

        var name = model.Name.Trim();
        if (await db.Topics.AnyAsync(t => t.ModuleId == model.ModuleId && t.Name == name && t.TopicId != model.TopicId))
        {
            return OperationResult.Fail(nameof(model.Name), "Môn học này đã có chủ đề cùng tên.");
        }

        topic.ModuleId = model.ModuleId;
        topic.Name = name;
        topic.Description = Clean(model.Description);
        topic.DisplayOrder = model.DisplayOrder;
        topic.IsActive = model.IsActive;

        if (!await TrySaveAsync())
        {
            return OperationResult.Fail(nameof(model.Name), "Môn học này đã có chủ đề cùng tên.");
        }

        await audit.LogAsync(AuditActions.TopicUpdated, topic.Name);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SetActiveAsync(int id, bool active)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(t => t.TopicId == id);
        if (topic is null)
        {
            return OperationResult.Fail("Chủ đề không còn tồn tại.");
        }

        topic.IsActive = active;
        await db.SaveChangesAsync();
        await audit.LogAsync(AuditActions.TopicStatusChanged, topic.Name, active ? "Activated" : "Deactivated");
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var topic = await db.Topics.FirstOrDefaultAsync(t => t.TopicId == id);
        if (topic is null)
        {
            return OperationResult.Fail("Chủ đề không còn tồn tại.");
        }

        db.Topics.Remove(topic);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Foreign keys to Topic use Restrict (see ApplicationDbContext), so referenced topics cannot be removed.
            db.ChangeTracker.Clear();
            return OperationResult.Fail("Chủ đề vẫn được câu hỏi, bài thực hành hoặc bài thi sử dụng nên không thể xoá. Hãy ngừng kích hoạt thay vì xoá.");
        }

        await audit.LogAsync(AuditActions.TopicDeleted, topic.Name);
        return OperationResult.Ok();
    }

    public async Task<List<SelectListItem>> GetModuleOptionsAsync() =>
        await db.Modules.AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new SelectListItem { Value = m.ModuleId.ToString(), Text = m.IsActive ? m.Name : m.Name + " (inactive)" })
            .ToListAsync();

    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}