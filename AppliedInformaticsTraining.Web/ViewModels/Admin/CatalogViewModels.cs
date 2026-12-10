using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.Admin;

// ---------- Modules ----------

public class ModuleFilter
{
    public string? Search { get; set; }

    /// <summary>"active", "inactive" or empty for all.</summary>
    public string? Status { get; set; }

    public int Page { get; set; } = 1;
}

public class ModuleListItemViewModel
{
    public int ModuleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int TopicCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ModuleIndexViewModel
{
    public ModuleFilter Filter { get; set; } = new();
    public PaginatedList<ModuleListItemViewModel> Modules { get; set; } = null!;
}

public class ModuleFormViewModel
{
    public int ModuleId { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Module name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class ModuleDetailsViewModel
{
    public int ModuleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<TopicListItemViewModel> Topics { get; set; } = new();
}

// ---------- Topics ----------

public class TopicFilter
{
    public int? ModuleId { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
}

public class TopicListItemViewModel
{
    public int TopicId { get; set; }
    public int ModuleId { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

public class TopicIndexViewModel
{
    public TopicFilter Filter { get; set; } = new();
    public PaginatedList<TopicListItemViewModel> Topics { get; set; } = null!;
    public List<SelectListItem> ModuleOptions { get; set; } = new();
}

public class TopicFormViewModel
{
    public int TopicId { get; set; }

    [Required(ErrorMessage = "Please choose a module.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a module.")]
    [Display(Name = "Module")]
    public int ModuleId { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Topic name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(0, 10000)]
    [Display(Name = "Display order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public List<SelectListItem> ModuleOptions { get; set; } = new();
}

public class CatalogStats
{
    public int Modules { get; set; }
    public int ActiveModules { get; set; }
    public int Topics { get; set; }
    public int ActiveTopics { get; set; }
}