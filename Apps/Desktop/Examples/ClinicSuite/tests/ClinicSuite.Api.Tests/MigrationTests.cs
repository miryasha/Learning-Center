using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Api.Tests;

[Collection(ApiTestGroup.Name)]
public class MigrationTests(ClinicApiFactory api)
{
    [Fact]
    public void The_model_has_no_changes_without_a_migration()
    {
        using var db = api.Database.NewContext();

        Assert.False(db.Database.HasPendingModelChanges(),
            "The model changed but no migration was added. Run: dotnet ef migrations add <Name> --project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api");
    }

    [Fact]
    public async Task Every_migration_applies_to_an_empty_database()
    {
        await using var db = api.Database.NewContext();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
    }

    [Fact]
    public async Task The_migration_tools_reach_the_database_without_starting_the_api()
    {
        // The bundle (efbundle.exe) runs on servers where the API's settings are not there yet. It must make its
        // DbContext from DesignTimeClinicDbContextFactory, which reads ConnectionStrings__Clinic like the API does.
        // ClinicApiFactory set that variable to this run's test database.
        await using var db = new ClinicSuite.Data.DesignTimeClinicDbContextFactory().CreateDbContext([]);

        var expected = new SqlConnectionStringBuilder(api.Database.ConnectionString);
        var actual = new SqlConnectionStringBuilder(db.Database.GetConnectionString());   // EF adds an Application Name
        Assert.Equal((expected.DataSource, expected.InitialCatalog), (actual.DataSource, actual.InitialCatalog));
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }
}
