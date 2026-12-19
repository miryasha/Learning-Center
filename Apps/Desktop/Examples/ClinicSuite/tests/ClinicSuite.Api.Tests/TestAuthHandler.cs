using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicSuite.Api.Tests;

/// <summary>
/// Stands in for Windows sign-in, which the in-memory test server cannot do. The test says who it is with the X-Test-User
/// header, and which Windows group with X-Test-Group. No header: not signed in.
/// </summary>
public sealed class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string UserHeader = "X-Test-User";
    public const string GroupHeader = "X-Test-Group";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(UserHeader, out var user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
        var group = Request.Headers.TryGetValue(GroupHeader, out var g) ? g.ToString() : ClinicApiFactory.StaffGroup;
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, user.ToString()), new Claim(ClaimTypes.Role, group)], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
