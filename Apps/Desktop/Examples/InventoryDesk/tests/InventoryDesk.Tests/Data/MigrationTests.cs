using Microsoft.EntityFrameworkCore;

namespace InventoryDesk.Tests.Data;

public sealed class MigrationTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    /// <summary>
    /// Fails when someone changed an entity or a configuration but forgot "dotnet ef migrations add".
    /// The fix is to add the migration, not to change this test.
    /// </summary>
    [Fact]
    public void The_migrations_match_the_model()
    {
        using var db = _database.Factory.CreateDbContext();

        Assert.False(db.Database.HasPendingModelChanges(), "The model changed without a migration. Run dotnet ef migrations add <Name>.");
    }
}
