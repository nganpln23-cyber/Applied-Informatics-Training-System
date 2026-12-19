using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>One session (buổi học) of a class timetable. Generated weekly from the start date, then editable.</summary>
public class ClassSession
{
    public int SessionId { get; set; }

    public int ClassId { get; set; }
    public CourseClass? Class { get; set; }

    /// <summary>1..SessionCount.</summary>
    public int SessionNumber { get; set; }

    public DateTime Date { get; set; }

    public TimeOnly StartTime { get; set; } = new(7, 30);

    public TimeOnly EndTime { get; set; } = new(10, 30);

    [StringLength(50)]
    public string? Room { get; set; }

    [StringLength(200)]
    public string? Content { get; set; }
}
