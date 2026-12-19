namespace TimeLog.Models;

/// <summary>Something you track time against: name, color, archived flag.</summary>
public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>A color for the screen, as #RRGGBB.</summary>
    public string Color { get; set; } = "#5B34C9";

    /// <summary>An archived project keeps its old entries but cannot get new ones.</summary>
    public bool IsArchived { get; set; }
}
