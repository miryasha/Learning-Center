using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TimeLog.Data;

namespace TimeLog.Tests;

/// <summary>
/// A real SQLite database that lives in memory for one test. The connection stays open for the test's lifetime
/// (an in-memory database disappears when its last connection closes). It is built with the real migrations,
/// so every test that uses it also proves the migrations work.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    /// <param name="interceptors">Optional EF Core interceptors, such as a <see cref="QueryGate"/>.</param>
    public SqliteTestDatabase(params IInterceptor[] interceptors)
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<TimeLogDbContext>().UseSqlite(_connection).AddInterceptors(interceptors).Options;
        Factory = new ContextFactory(options);

        using var db = Factory.CreateDbContext();
        db.Database.Migrate();
    }

    public IDbContextFactory<TimeLogDbContext> Factory { get; }

    public void Dispose() => _connection.Dispose();

    private sealed class ContextFactory(DbContextOptions<TimeLogDbContext> options) : IDbContextFactory<TimeLogDbContext>
    {
        public TimeLogDbContext CreateDbContext() => new(options);
    }
}
