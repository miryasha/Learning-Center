using System.Net;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.ApiClient;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the typed clients (needs the Microsoft.Extensions.Http package: AddHttpClient, module 08). Each request
    /// carries the user's Windows sign-in (DefaultCredentials), so nobody types or stores a password.
    /// With Microsoft Entra ID instead, a DelegatingHandler (an "AuthHeaderHandler") would add the user's token here.
    /// </summary>
    public static IServiceCollection AddClinicApiClient(this IServiceCollection services, Uri baseAddress)
    {
        ArgumentNullException.ThrowIfNull(baseAddress);
        void Configure(HttpClient client)
        {
            client.BaseAddress = baseAddress;
            client.Timeout = TimeSpan.FromSeconds(30);
        }
        // The user's own Windows credentials on every request. PooledConnectionLifetime lets a long-running desktop app
        // pick up DNS changes even when a client lives as long as the window.
        static HttpMessageHandler WindowsSignIn() => new SocketsHttpHandler
        {
            Credentials = CredentialCache.DefaultCredentials,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        };

        services.AddHttpClient<IPatientsApi, PatientsApi>(Configure).ConfigurePrimaryHttpMessageHandler(WindowsSignIn);
        services.AddHttpClient<ISchedulingApi, SchedulingApi>(Configure).ConfigurePrimaryHttpMessageHandler(WindowsSignIn);
        services.AddHttpClient<IBillingApi, BillingApi>(Configure).ConfigurePrimaryHttpMessageHandler(WindowsSignIn);
        services.AddHttpClient<ISessionApi, SessionApi>(Configure).ConfigurePrimaryHttpMessageHandler(WindowsSignIn);
        return services;
    }
}
