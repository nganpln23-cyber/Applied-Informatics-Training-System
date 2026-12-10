namespace AppliedInformaticsTraining.Web.ViewModels;

/// <summary>Live counters shown on the public home page.</summary>
public class HomeStatsViewModel
{
    public int Modules { get; set; }
    public int Topics { get; set; }
    public int Questions { get; set; }
    public int Exams { get; set; }
    public int PracticalTasks { get; set; }
}
