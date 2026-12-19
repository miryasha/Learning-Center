using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TimeLog.Models;
using TimeLog.Services;

namespace TimeLog.Data;

/// <summary>
/// The EF Core context: DbSet&lt;TimeEntry&gt;, DbSet&lt;Project&gt;, and their configuration.
/// Never keep one alive: services create a short-lived context per operation from IDbContextFactory.
/// </summary>
public sealed class TimeLogDbContext(DbContextOptions<TimeLogDbContext> options) : DbContext(options)
{
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    public DbSet<Project> Projects => Set<Project>();

    /// <summary>
    /// SQLite hands back every DateTime with Kind = Unspecified. Every time here is stored in UTC, so mark it as UTC on
    /// the way out; then ToLocalTime() on screen is always right.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(project =>
        {
            project.Property(p => p.Name).IsRequired().HasMaxLength(ProjectService.NameMaxLength).UseCollation("NOCASE");
            project.HasIndex(p => p.Name).IsUnique();   // "Website" and "website" are the same project
            project.Property(p => p.Color).IsRequired().HasMaxLength(7);
        });

        modelBuilder.Entity<TimeEntry>(entry =>
        {
            entry.HasOne<Project>().WithMany().HasForeignKey(e => e.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entry.Property(e => e.Note).IsRequired().HasMaxLength(TimeEntryService.NoteMaxLength);
            entry.HasIndex(e => e.StartUtc);   // the report and the overlap check search by time
            entry.HasIndex(e => e.EndUtc);
        });
    }

    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        toDatabase => toDatabase,
        fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));
}
