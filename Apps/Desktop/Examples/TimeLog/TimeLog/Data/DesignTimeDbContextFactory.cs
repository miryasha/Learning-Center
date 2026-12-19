using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TimeLog.Data;

/// <summary>
/// Lets "dotnet ef" build the context at design time, to create migrations. The running app never uses it.
/// The file name does not matter: migrations are generated from the model, not from a database.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TimeLogDbContext>
{
    public TimeLogDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<TimeLogDbContext>().UseSqlite("Data Source=design-time.db").Options);
}
