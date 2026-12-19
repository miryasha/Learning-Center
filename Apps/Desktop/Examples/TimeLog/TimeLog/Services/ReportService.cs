using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>
/// Totals per project per week. Pure calculation: no database, no clock, no screen, so it is easy to test.
/// Weeks run Monday to Sunday in the user's time zone. An entry that crosses into another week is cut at the boundary,
/// and a running entry counts up to "now".
/// </summary>
public sealed class ReportService(TimeZoneInfo zone)
{
    /// <summary>The Monday of the week that contains <paramref name="day"/>.</summary>
    public static DateOnly WeekStartOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>The week that contains <paramref name="anyDay"/>, as UTC times: [Monday 00:00, next Monday 00:00).</summary>
    public (DateTime StartUtc, DateTime EndUtc) WeekBoundsUtc(DateOnly anyDay)
    {
        var monday = WeekStartOf(anyDay);
        return (ToUtc(monday), ToUtc(monday.AddDays(7)));
    }

    public WeekReport BuildWeek(DateOnly anyDay, IEnumerable<TimeEntry> entries, IEnumerable<Project> projects, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(projects);

        var (weekStart, weekEnd) = WeekBoundsUtc(anyDay);
        var byId = projects.ToDictionary(p => p.Id);

        var totals = entries
            .Select(e => (e.ProjectId, Time: Overlap(e.StartUtc, e.EndUtc ?? nowUtc, weekStart, weekEnd)))
            .Where(x => x.Time > TimeSpan.Zero)
            .GroupBy(x => x.ProjectId)
            .Select(g =>
            {
                var project = byId.GetValueOrDefault(g.Key);
                return new ProjectTotal(g.Key, project?.Name ?? $"Project {g.Key}", project?.Color ?? "#6B6680",
                                        g.Aggregate(TimeSpan.Zero, (sum, x) => sum + x.Time));
            })
            .OrderByDescending(t => t.Total)
            .ThenBy(t => t.ProjectName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new WeekReport(WeekStartOf(anyDay), totals);
    }

    /// <summary>How much of [start, end) falls inside [from, to).</summary>
    private static TimeSpan Overlap(DateTime start, DateTime end, DateTime from, DateTime to)
    {
        var a = start > from ? start : from;
        var b = end < to ? end : to;
        return b > a ? b - a : TimeSpan.Zero;
    }

    /// <summary>Local midnight as UTC. Where the clocks jump forward at midnight, that midnight does not exist: use 01:00.</summary>
    private DateTime ToUtc(DateOnly day)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);
        if (zone.IsInvalidTime(local))
            local = local.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }
}
