namespace TimeLog.Models;

/// <summary>The weekly report: the week (Monday to Sunday) and the time per project, biggest first.</summary>
public sealed record WeekReport(DateOnly WeekStart, IReadOnlyList<ProjectTotal> Totals)
{
    public DateOnly WeekEnd => WeekStart.AddDays(6);

    public TimeSpan GrandTotal => Totals.Aggregate(TimeSpan.Zero, (sum, row) => sum + row.Total);
}
