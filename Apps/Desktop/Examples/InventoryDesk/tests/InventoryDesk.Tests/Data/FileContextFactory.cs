using InventoryDesk.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Tests.Data;

/// <summary>A context factory for a real database file, as the app has: for the tests that back up, migrate and restore files.</summary>
public sealed class FileContextFactory(string connectionString) : IDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);
}
