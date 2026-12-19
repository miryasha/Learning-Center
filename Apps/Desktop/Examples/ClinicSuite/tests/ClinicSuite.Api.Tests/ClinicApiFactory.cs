using ClinicSuite.ApiClient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.Api.Tests;

/// <summary>
/// The real API (Program.cs, controllers, services, EF Core) in memory, on a fresh test database. The "Testing"
/// environment behaves like a server: the staff group is required, as in production.
/// </summary>
public sealed class ClinicApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string StaffGroup = @"CONTOSO\ClinicStaff";

    public TestDatabase Database { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Database = await TestDatabase.CreateAsync();
        // Program.cs reads these while it builds; environment variables are visible to it at that moment.
        Environment.SetEnvironmentVariable("ConnectionStrings__Clinic", Database.ConnectionString);
        Environment.SetEnvironmentVariable("Auth__StaffGroup", StaffGroup);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DeleteAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            // Windows sign-in (Negotiate) needs a real Kestrel connection, which the in-memory server does not have.
            // So the tests swap it for TestAuthHandler: same policy, same roles, the user comes from a header.
            services.AddAuthentication()
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            services.Configure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            });
            services.AddSingleton<IAuthenticationSchemeProvider, WithoutWindowsSignIn>();
        });
    }

    /// <summary>An HttpClient signed in as <paramref name="user"/> (a member of the staff group unless told otherwise).</summary>
    public HttpClient SignedIn(string user = @"CONTOSO\ana", string? group = null)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, user);
        if (group is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.GroupHeader, group);
        }
        return client;
    }

    public PatientsApi Patients(string user = @"CONTOSO\ana") => new(SignedIn(user));

    public SchedulingApi Scheduling() => new(SignedIn());

    public BillingApi Billing() => new(SignedIn());
}

[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ClinicApiFactory>
{
    public const string Name = "API";
}
