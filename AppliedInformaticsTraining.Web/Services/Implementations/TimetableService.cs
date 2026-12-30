using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Classes;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class TimetableService(ApplicationDbContext db, TimeProvider clock) : ITimetableService
{
    /// <summary>A session must cover at least this much of a period to occupy it (07:30 to 10:30 is tiết 1 to 4, not 5).</summary>
    private const int MinOverlapMinutes = 15;

    public async Task<TimetableViewModel> GetAsync(string userId, bool isInstructor, DateTime? week, int? classId, bool list,
        bool singleClass = false, CancellationToken ct = default)
    {
        var today = clock.GetLocalNow().Date;
        // Dates far outside any course come from hand-typed addresses; show this week instead.
        var day = week is { } w && Math.Abs((w - today).TotalDays) < 3660 ? w : today;
        var monday = MondayOf(day);

        var mine = db.Classes.AsNoTracking().Where(c => isInstructor
            ? c.InstructorId == userId
            : c.Enrollments.Any(e => e.LearnerId == userId && !e.IsDeleted));
        var classes = await mine.OrderByDescending(c => c.StartDate).ThenBy(c => c.Code)
            .Select(c => new { c.ClassId, c.Code, c.Name }).ToListAsync(ct);
        if (classes.All(c => c.ClassId != classId)) classId = null;

        var all = await mine.SelectMany(c => c.Sessions, (c, s) => new TimetableEntry
        {
            ClassId = c.ClassId,
            ClassCode = c.Code,
            ClassName = c.Name,
            ModuleName = c.Module!.Name,
            InstructorName = c.Instructor!.FullName,
            SessionNumber = s.SessionNumber,
            Date = s.Date,
            Start = s.StartTime,
            End = s.EndTime,
            Room = s.Room,
            Content = s.Content
        }).ToListAsync(ct);

        // Conflicts are looked for before the class filter, so a filtered view still warns about them.
        foreach (var sameDay in all.GroupBy(e => e.Date.Date)) MarkConflicts(sameDay.ToList());

        var shown = all.Where(e => classId is null || e.ClassId == classId)
            .OrderBy(e => e.Date).ThenBy(e => e.Start).ThenBy(e => e.ClassCode).ToList();
        if (singleClass && week is null && !shown.Any(e => MondayOf(e.Date) == monday))
        {
            var nearest = shown.FirstOrDefault(e => e.Date >= today) ?? shown.LastOrDefault();
            if (nearest is not null) monday = MondayOf(nearest.Date);
        }
        var inWeek = shown.Where(e => e.Date >= monday && e.Date < monday.AddDays(7)).ToList();
        foreach (var sameDay in inWeek.GroupBy(e => e.Date.Date)) Place(sameDay.ToList());

        return new TimetableViewModel
        {
            Today = today,
            WeekStart = monday,
            IsList = list,
            IsInstructor = isInstructor,
            ClassId = classId,
            IsSingleClass = singleClass,
            Classes = classes.Select(c => (c.ClassId, $"{c.Code} · {c.Name}")).ToList(),
            Weeks = WeeksBetween(shown.Select(e => MondayOf(e.Date)).Append(monday).Append(MondayOf(today)).ToList()),
            Entries = list ? shown : inWeek,
            NextSessionDate = shown.FirstOrDefault(e => e.Date >= monday.AddDays(7))?.Date
        };
    }

    public static DateTime MondayOf(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>First and last period a session occupies; a session outside every period goes to the nearest one.</summary>
    public static (int First, int Last) PeriodsOf(TimeOnly start, TimeOnly end)
    {
        var hit = TimetablePeriod.All.Where(p =>
        {
            var from = Math.Max(Minute(p.Start), Minute(start));
            var to = Math.Min(Minute(p.End), Minute(end));
            return to - from >= MinOverlapMinutes;
        }).Select(p => p.Number).ToList();
        if (hit.Count > 0) return (hit[0], hit[^1]);
        var nearest = TimetablePeriod.All.MinBy(p => Math.Abs(Minute(p.Start) - Minute(start)))!.Number;
        return (nearest, nearest);
    }

    private static int Minute(TimeOnly t) => t.Hour * 60 + t.Minute;

    private static List<DateTime> WeeksBetween(List<DateTime> mondays)
    {
        var weeks = new List<DateTime>();
        for (var d = mondays.Min(); d <= mondays.Max(); d = d.AddDays(7)) weeks.Add(d);
        return weeks;
    }

    private static void MarkConflicts(List<TimetableEntry> day)
    {
        foreach (var a in day)
            a.IsConflict = day.Any(b => !ReferenceEquals(a, b) && a.Start < b.End && b.Start < a.End);
    }

    /// <summary>Sets the periods of one day's blocks and puts blocks that share a period in separate lanes.</summary>
    private static void Place(List<TimetableEntry> day)
    {
        foreach (var e in day) (e.FirstPeriod, e.LastPeriod) = PeriodsOf(e.Start, e.End);

        var group = new List<TimetableEntry>();
        var groupEnd = 0;
        foreach (var e in day.OrderBy(e => e.FirstPeriod).ThenBy(e => e.Start))
        {
            if (e.FirstPeriod > groupEnd)
            {
                CloseGroup(group);
                group.Clear();
            }
            var lane = 0;
            while (group.Any(g => g.Lane == lane && g.LastPeriod >= e.FirstPeriod)) lane++;
            e.Lane = lane;
            group.Add(e);
            groupEnd = Math.Max(groupEnd, e.LastPeriod);
        }
        CloseGroup(group);
    }

    private static void CloseGroup(List<TimetableEntry> group)
    {
        if (group.Count == 0) return;
        var lanes = group.Max(e => e.Lane) + 1;
        foreach (var e in group) e.LaneCount = lanes;
    }
}
