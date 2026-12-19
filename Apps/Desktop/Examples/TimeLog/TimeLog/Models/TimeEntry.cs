namespace TimeLog.Models;

/// <summary>One block of time: project, start, end, note. Times are stored in UTC and shown in local time.</summary>
public class TimeEntry
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime? EndUtc { get; set; }   // null while the timer runs
    public string Note { get; set; } = "";
}
