namespace AppliedInformaticsTraining.Web.ViewModels.Classes;

/// <summary>One teaching period (tiết) of the day.</summary>
public sealed record TimetablePeriod(int Number, TimeOnly Start)
{
    public const int Minutes = 45;

    /// <summary>First period of the evening; the "buổi tối" switch hides everything from here on.</summary>
    public const int FirstEvening = 13;

    public TimeOnly End => Start.AddMinutes(Minutes);
    public bool IsEvening => Number >= FirstEvening;

    /// <summary>The 16 periods printed on the university timetable.</summary>
    public static readonly IReadOnlyList<TimetablePeriod> All = new TimeOnly[]
    {
        new(7, 0), new(7, 50), new(8, 35), new(9, 50), new(10, 35), new(11, 25),
        new(13, 0), new(13, 50), new(14, 35), new(15, 50), new(16, 40), new(17, 25),
        new(18, 15), new(19, 5), new(19, 50), new(20, 35)
    }.Select((start, i) => new TimetablePeriod(i + 1, start)).ToList();
}

/// <summary>One class session, with its place in the weekly grid once the week has been laid out.</summary>
public sealed class TimetableEntry
{
    public int ClassId { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public string ClassName { get; init; } = string.Empty;
    public string ModuleName { get; init; } = string.Empty;
    public string InstructorName { get; init; } = string.Empty;
    public int SessionNumber { get; init; }
    public DateTime Date { get; init; }
    public TimeOnly Start { get; init; }
    public TimeOnly End { get; init; }
    public string? Room { get; init; }
    public string? Content { get; init; }

    /// <summary>Another session of the same person runs at the same time.</summary>
    public bool IsConflict { get; set; }

    public int FirstPeriod { get; set; } = 1;
    public int LastPeriod { get; set; } = 1;

    /// <summary>Position among blocks that share periods: they are drawn side by side.</summary>
    public int Lane { get; set; }
    public int LaneCount { get; set; } = 1;
}

public sealed class TimetableViewModel
{
    public DateTime Today { get; init; }

    /// <summary>Monday of the week shown.</summary>
    public DateTime WeekStart { get; init; }

    public bool IsList { get; init; }
    public bool IsInstructor { get; init; }
    public int? ClassId { get; init; }

    /// <summary>Shown on the page of one class, so class names, links and the class filter are left out.</summary>
    public bool IsSingleClass { get; init; }

    /// <summary>Class id and code, for the filter.</summary>
    public IReadOnlyList<(int Id, string Text)> Classes { get; init; } = [];

    /// <summary>Mondays that can be picked.</summary>
    public IReadOnlyList<DateTime> Weeks { get; init; } = [];

    /// <summary>Sessions of the week, or every session in the list view, in date order.</summary>
    public IReadOnlyList<TimetableEntry> Entries { get; init; } = [];

    /// <summary>First session after the week shown; offered when the week is empty.</summary>
    public DateTime? NextSessionDate { get; init; }
}
