using System.Globalization;
using System.Text.Json.Serialization;
using ClinicSuite.Api.Common;
using ClinicSuite.Api.Features.Billing;
using ClinicSuite.Api.Features.Patients;
using ClinicSuite.Api.Features.Scheduling;
using ClinicSuite.Data;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// ---- Logging: Serilog, one line per event, Microsoft's own chatter only from Warning up ----
builder.Services.AddSerilog(log => log
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture));

// ---- Data: the connection string comes from configuration at run time ----
// Development: appsettings.Development.json (LocalDB with Windows sign-in: no password, so nothing secret in the file).
// Servers: the environment variable ConnectionStrings__Clinic, set by the deployment from the secret store. Never Git.
var connectionString = builder.Configuration.GetConnectionString("Clinic");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "The connection string 'Clinic' is not set. Set the environment variable ConnectionStrings__Clinic, " +
        "or run in Development (ASPNETCORE_ENVIRONMENT=Development) to use LocalDB.");
}
builder.Services.AddClinicData(connectionString);

// ---- Sign-in and permissions ----
// Windows sign-in (Negotiate): staff are already signed in to Windows, so the desktop sends who they are with every
// request and nobody types or stores a password. See docs/adr/0002-windows-sign-in.md.
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme).AddNegotiate();
var staffGroup = builder.Configuration["Auth:StaffGroup"];
if (string.IsNullOrWhiteSpace(staffGroup) && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Set Auth:StaffGroup (the Windows group of clinic staff) outside Development.");
}
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.ClinicStaff, policy =>
    {
        policy.RequireAuthenticatedUser();
        if (!string.IsNullOrWhiteSpace(staffGroup))
        {
            policy.RequireRole(staffGroup);
        }
    });

// ---- Controllers, errors and the features ----
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BusinessRuleExceptionHandler>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<IAuditLog, AuditLog>();
builder.Services.AddPatientsFeature();
builder.Services.AddSchedulingFeature();
builder.Services.AddBillingFeature();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment())
{
    // Outside a developer's PC the API only speaks HTTPS.
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Text("ok")).AllowAnonymous();

app.Logger.LogInformation("ClinicSuite API {Version} starting in {Environment}", ServerInfo.Version, app.Environment.EnvironmentName);
await app.EnsureDatabaseIsCurrentAsync();
await app.RunAsync();

/// <summary>The API's entry point. Public so the integration tests can start it with WebApplicationFactory.</summary>
public partial class Program;
