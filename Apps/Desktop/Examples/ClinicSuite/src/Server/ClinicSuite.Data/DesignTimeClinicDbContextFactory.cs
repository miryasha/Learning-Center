using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClinicSuite.Data;

/// <summary>
/// How the <c>dotnet ef</c> tools and the migration bundle (<c>efbundle.exe</c>) make a <see cref="ClinicDbContext"/>
/// without starting the API. Without it they would run the API's Program.cs, which rightly refuses to start on a server
/// that has no connection string yet, so the bundle could never upgrade a server.
/// The connection: the bundle's <c>--connection</c> argument wins; else the environment variable
/// <c>ConnectionStrings__Clinic</c>; else the developer database in LocalDB (the same as appsettings.Development.json).
/// </summary>
public sealed class DesignTimeClinicDbContextFactory : IDesignTimeDbContextFactory<ClinicDbContext>
{
    public const string DeveloperDatabase = @"Server=(localdb)\MSSQLLocalDB;Database=ClinicSuite;Integrated Security=true";

    public ClinicDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Clinic");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = DeveloperDatabase;
        }
        return new ClinicDbContext(new DbContextOptionsBuilder<ClinicDbContext>().UseSqlServer(connectionString).Options);
    }
}
