using ClinicSuite.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Shell.Tests.Ui;

/// <summary>
/// A brand-new SQL Server database for one UI test, built by the real migrations, deleted at the end.
/// LocalDB by default; set CLINICSUITE_TEST_SQL to use another server (for example SQL Server Express).
/// </summary>
public sealed class TestDatabase
{
    private const string DefaultServer = @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true";

    private TestDatabase(string connectionString) => ConnectionString = connectionString;

    public string ConnectionString { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        var server = Environment.GetEnvironmentVariable("CLINICSUITE_TEST_SQL") ?? DefaultServer;
        var builder = new SqlConnectionStringBuilder(server) { InitialCatalog = "ClinicSuiteUiTests_" + Guid.NewGuid().ToString("N")[..12] };
        var database = new TestDatabase(builder.ConnectionString);
        await using var db = database.NewContext();
        await db.Database.MigrateAsync();
        return database;
    }

    public async Task DeleteAsync()
    {
        // The API may still hold pooled connections; clear them so the database can be dropped.
        SqlConnection.ClearAllPools();
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }

    private ClinicDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ClinicDbContext>().UseSqlServer(ConnectionString).Options);
}
