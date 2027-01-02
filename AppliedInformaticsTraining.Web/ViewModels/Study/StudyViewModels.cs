using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.Study;

public record PointSource(string Label, int Count, int Each, int Points);

public record BadgeViewModel(string Name, string Description, string Icon, int Current, int Target)
{
    public bool Earned => Current >= Target;
    public int Percent => Target == 0 ? 100 : Math.Min(100, Current * 100 / Target);
}

public record LeaderboardRow(int Rank, string Name, int Points, bool IsMe);

public class AchievementsViewModel
{
    public int Points { get; init; }
    public int StreakDays { get; init; }
    public List<PointSource> Sources { get; init; } = [];
    public List<BadgeViewModel> Badges { get; init; } = [];
    public List<LeaderboardRow> Leaderboard { get; init; } = [];
}

public class StudyPlanFormViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mục tiêu."), StringLength(150, MinimumLength = 3, ErrorMessage = "Mục tiêu phải từ 3 đến 150 ký tự.")]
    [Display(Name = "Kỳ thi bạn nhắm tới")]
    public string Goal { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn ngày thi."), DataType(DataType.Date)]
    [Display(Name = "Ngày thi")]
    public DateOnly? TargetDate { get; set; }

    [Display(Name = "Môn cần ôn")]
    public int? ModuleId { get; set; }

    public IEnumerable<SelectListItem> Modules { get; set; } = [];
}

public record StudyPlanItemViewModel(int ItemId, DateOnly Day, StudyPlanItemKind Kind, int? TopicId, string Title, string Detail,
    string Href, bool IsDone, bool DoneByWork);

public class StudyPlanViewModel
{
    public StudyPlanFormViewModel Form { get; set; } = new();
    public bool HasPlan { get; init; }
    public string Goal { get; init; } = string.Empty;
    public DateOnly TargetDate { get; init; }
    public DateOnly Today { get; init; }
    public int DaysLeft => Math.Max(0, TargetDate.DayNumber - Today.DayNumber);
    public List<StudyPlanItemViewModel> Items { get; init; } = [];
    public int Done => Items.Count(i => i.IsDone);
    public int Overdue => Items.Count(i => !i.IsDone && i.Day < Today);
}

public record ReminderViewModel(string Icon, string Text, string Href, bool IsUrgent = false);
