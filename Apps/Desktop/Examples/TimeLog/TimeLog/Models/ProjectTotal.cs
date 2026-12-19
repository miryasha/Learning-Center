namespace TimeLog.Models;

/// <summary>One row of the weekly report: how long was spent on one project.</summary>
public sealed record ProjectTotal(int ProjectId, string ProjectName, string Color, TimeSpan Total);
