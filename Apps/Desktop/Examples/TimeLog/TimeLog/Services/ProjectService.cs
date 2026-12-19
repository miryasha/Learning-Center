using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TimeLog.Data;
using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>
/// The project rules: a name is required, at most 60 characters, and unique (ignoring case); a color is #RRGGBB;
/// a project with a running timer cannot be archived. Archiving keeps the old entries in the reports.
/// </summary>
public sealed partial class ProjectService(IDbContextFactory<TimeLogDbContext> factory)
{
    public const int NameMaxLength = 60;

    /// <summary>Every project, active ones first, then by name.</summary>
    public async Task<IReadOnlyList<Project>> ListAsync(bool includeArchived)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Projects.AsNoTracking()
            .Where(p => includeArchived || !p.IsArchived)
            .OrderBy(p => p.IsArchived)
            .ThenBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Project> AddAsync(string name, string color)
    {
        name = CleanName(name);
        if (!HexColor().IsMatch(color ?? ""))
            throw new BusinessRuleException("Choose a color.");

        await using var db = await factory.CreateDbContextAsync();
        await RequireUniqueNameAsync(db, name, exceptId: 0);

        var project = new Project { Name = name, Color = color! };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project;
    }

    public async Task<Project> RenameAsync(int projectId, string newName)
    {
        newName = CleanName(newName);
        await using var db = await factory.CreateDbContextAsync();
        var project = await FindAsync(db, projectId);
        await RequireUniqueNameAsync(db, newName, exceptId: projectId);

        project.Name = newName;
        await db.SaveChangesAsync();
        return project;
    }

    /// <summary>Archives a project (it leaves the timer's list) or restores it.</summary>
    public async Task<Project> SetArchivedAsync(int projectId, bool archived)
    {
        await using var db = await factory.CreateDbContextAsync();
        var project = await FindAsync(db, projectId);
        if (archived && await db.TimeEntries.AnyAsync(e => e.ProjectId == projectId && e.EndUtc == null))
            throw new BusinessRuleException($"The timer is running on {project.Name}. Stop it before you archive the project.");

        project.IsArchived = archived;
        await db.SaveChangesAsync();
        return project;
    }

    private static string CleanName(string? name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0)
            throw new BusinessRuleException("Type a name for the project.");
        if (name.Length > NameMaxLength)
            throw new BusinessRuleException($"A project name can be at most {NameMaxLength} characters.");
        return name;
    }

    private static async Task<Project> FindAsync(TimeLogDbContext db, int projectId)
        => await db.Projects.SingleOrDefaultAsync(p => p.Id == projectId)
           ?? throw new BusinessRuleException("This project no longer exists. Go back and reload the list.");

    private static async Task RequireUniqueNameAsync(TimeLogDbContext db, string name, int exceptId)
    {
        // NOCASE: SQLite compares ignoring case (A-Z). The Name column's unique index does the same: the last safety net.
        if (await db.Projects.AnyAsync(p => p.Id != exceptId && EF.Functions.Collate(p.Name, "NOCASE") == name))
            throw new BusinessRuleException($"There is already a project called {name}.");
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColor();
}
