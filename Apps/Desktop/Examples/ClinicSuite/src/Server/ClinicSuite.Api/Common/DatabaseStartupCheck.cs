using ClinicSuite.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Api.Common;

public static class DatabaseStartupCheck
{
    /// <summary>
    /// Refuses to start when the database is behind the code. Migrations are applied by the release pipeline (a migration
    /// bundle), never by the running API and never from a user's PC (module 12). Failing here, with the fix in the log,
    /// beats failing later on every request with "Invalid object name".
    /// </summary>
    public static async Task EnsureDatabaseIsCurrentAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count == 0)
        {
            return;
        }
        app.Logger.LogCritical(
            "The database is missing {Count} migration(s): {Migrations}. On a developer PC run: dotnet ef database update " +
            "--project src/Server/ClinicSuite.Data --startup-project src/Server/ClinicSuite.Api. On a server run the " +
            "release's migration bundle (docs/runbooks/release.md).",
            pending.Count, pending);
        throw new InvalidOperationException($"The database is missing {pending.Count} migration(s). See the log for the fix.");
    }
}
