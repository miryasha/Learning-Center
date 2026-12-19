using InventoryDesk.Core.Backups;
using InventoryDesk.Core.Products;
using InventoryDesk.Core.Stock;
using InventoryDesk.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryDesk.Data;

/// <summary>Registers everything the Data project provides. The App calls this once, in App.xaml.cs.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the context factory, the repositories, the product queries, backups and the upgrader.
    /// <paramref name="options"/> builds the <see cref="DatabaseOptions"/> once the container exists, so the App can fill
    /// them from its settings (IOptions). Needs an <c>IClock</c> and logging, which the App registers.
    /// </summary>
    public static IServiceCollection AddInventoryData(this IServiceCollection services, Func<IServiceProvider, DatabaseOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        services.AddSingleton(options);
        services.AddDbContextFactory<AppDbContext>(
            (provider, o) => o.UseSqlite(provider.GetRequiredService<DatabaseOptions>().ConnectionString));

        // Repositories and queries hold no state (they create a context per call), so one instance is enough.
        services.AddSingleton<IProductRepository, ProductRepository>();
        services.AddSingleton<IProductQueries, ProductQueries>();
        services.AddSingleton<IStockRepository, StockRepository>();

        services.AddSingleton<IBackupService, BackupService>();
        services.AddSingleton<DatabaseUpgrader>();
        return services;
    }
}
