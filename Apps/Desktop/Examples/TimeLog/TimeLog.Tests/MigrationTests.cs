using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TimeLog.Data;

namespace TimeLog.Tests;

/// <summary>The migrations match the model, and they build a working database from nothing.</summary>
public sealed class MigrationTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    /// <summary>
    /// Fails when someone changed an entity or the context but forgot "dotnet ef migrations add".
    /// The fix is to add the migration, not to change this test.
    /// </summary>
    [Fact]
    public void The_migrations_match_the_model()
    {
        using var database = new SqliteTestDatabase();
        using var db = database.Factory.CreateDbContext();

        Assert.False(db.Database.HasPendingModelChanges(), "The model changed without a migration. Run dotnet ef migrations add <Name>.");
    }

    [Fact]
    public void The_migrations_build_an_empty_database_file_from_nothing()
    {
        var file = _folder.File("timelog.db");
        var options = new DbContextOptionsBuilder<TimeLogDbContext>().UseSqlite($"Data Source={file}").Options;

        using (var db = new TimeLogDbContext(options))
        {
            db.Database.Migrate();

            Assert.Equal(new[] { "InitialCreate", "AddProjectArchive" },
                         db.Database.GetAppliedMigrations().Select(m => m.Split('_', 2)[1]));
            Assert.Empty(db.Projects);
            Assert.Empty(db.TimeEntries);
        }

        SqliteConnection.ClearAllPools();
        Assert.True(new FileInfo(file).Length > 0);
    }
}
