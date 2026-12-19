using InventoryDesk.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Tests.Data;

/// <summary>
/// A real SQLite database that lives in memory for one test. The connection stays open for the test's lifetime
/// (an in-memory database disappears when its last connection closes). It is built with the real migrations,
/// so every data test also proves the migrations work.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public SqliteTestDatabase()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        Factory = new ContextFactory(options);

        using var db = Factory.CreateDbContext();
        db.Database.Migrate();
    }

    public IDbContextFactory<AppDbContext> Factory { get; }

    public void Dispose() => _connection.Dispose();

    private sealed class ContextFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }
}
