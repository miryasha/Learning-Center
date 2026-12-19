using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.Data;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the DbContext. On a server, one DbContext per HTTP request (scoped) is the normal shape: each request
    /// is short and has its own scope. The desktop examples use a factory instead, because a window lives for hours.
    /// </summary>
    public static IServiceCollection AddClinicData(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<ClinicDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}
