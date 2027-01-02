using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.Analytics;

public class AnalyticsFilter
{
    /// <summary>Only learners of this class (one of the instructor's classes).</summary>
    public int? ClassId { get; set; }

    /// <summary>Set by the server, never bound: restricts the data to learners of this instructor's classes.</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string? ScopeInstructorId { get; set; }

    public int? ModuleId { get; set; }
    public int? TopicId { get; set; }
    public LearningActivitySource? Source { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    /// <summary>Defaults: the last 30 days.</summary>
    public (DateTime FromUtc, DateTime ToUtcExclusive) Range()
    {
        var to = (To ?? DateTime.UtcNow).Date.AddDays(1);
        var from = (From ?? to.AddDays(-30)).Date;
        if (from >= to)
        {
            from = to.AddDays(-1);
        }
        return (from, to);
    }
}

public class AnalyticsKpis
{
    public int ActiveLearners { get; set; }
    public int AnswersRecorded { get; set; }
    public double AverageAccuracy { get; set; }
    public int ExamAttempts { get; set; }
    public double? ExamPassRate { get; set; }
    public double? AverageExamScore { get; set; }
    public double? AverageSecondsPerQuestion { get; set; }
    public int PracticalsGraded { get; set; }
    public double? PracticalAverage { get; set; }
}

public class TopicAnalyticsRow
{
    public int TopicId { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public string TopicName { get; set; } = string.Empty;
    public int Learners { get; set; }
    public int Answers { get; set; }
    public double Accuracy { get; set; }
    public int CompletedLearners { get; set; }
    public double? AverageSeconds { get; set; }
}

public class QuestionAnalyticsRow
{
    public int QuestionId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string TopicName { get; set; } = string.Empty;
    public QuestionDifficulty Difficulty { get; set; }
    public int Attempts { get; set; }
    /// <summary>Difficulty index p = share of correct answers (0-1). Low p = hard question.</summary>
    public double DifficultyIndex { get; set; }
    /// <summary>Discrimination index D = p(top 27% learners) - p(bottom 27%). Null when too few learners.</summary>
    public double? Discrimination { get; set; }
    public double? AverageSeconds { get; set; }

    public string Flag => Attempts < 5 ? "Ít lượt trả lời"
        : Discrimination is < 0 ? "Cần xem lại: phân biệt âm"
        : DifficultyIndex < 0.3 ? "Rất khó"
        : DifficultyIndex > 0.9 ? "Rất dễ"
        : Discrimination is < 0.2 ? "Độ phân biệt thấp"
        : "OK";
}

/// <summary>Pass rate of one class in one module. An attempt counts for every module its questions come from.</summary>
public record ClassModulePassRow(string ClassName, string ModuleName, int Attempts, int Passed)
{
    public double PassRate => Attempts == 0 ? 0 : Math.Round(Passed * 100.0 / Attempts, 1);
}

/// <summary>Learner x topic accuracy. A missing cell means the learner has no answer in that topic.</summary>
public class MasteryHeatMap
{
    public List<(int TopicId, string Name)> Topics { get; init; } = [];
    public List<(string Name, Dictionary<int, double> Accuracy)> Learners { get; init; } = [];
}

public class LearnerAnalyticsRow
{
    public string LearnerId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int Answers { get; set; }
    public double Accuracy { get; set; }
    public int CompletedTopics { get; set; }
    public DateTime LastActive { get; set; }
    public bool AtRisk { get; set; }
}

public class AnalyticsViewModel
{
    public AnalyticsFilter Filter { get; set; } = new();
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public AnalyticsKpis Kpis { get; set; } = new();
    public List<TopicAnalyticsRow> Topics { get; set; } = [];
    public List<QuestionAnalyticsRow> Questions { get; set; } = [];
    public List<LearnerAnalyticsRow> Learners { get; set; } = [];
    public List<ClassModulePassRow> PassRates { get; set; } = [];
    public MasteryHeatMap HeatMap { get; set; } = new();
    public List<Progress.DailyActivityPoint> Daily { get; set; } = [];
    public IEnumerable<SelectListItem> Modules { get; set; } = [];
    public IEnumerable<SelectListItem> TopicOptions { get; set; } = [];
    public IEnumerable<SelectListItem> ClassOptions { get; set; } = [];
    public double WeakAccuracy { get; set; }
}
