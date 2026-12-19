using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.Extensions.Options;

namespace ClinicSuite.Api.Tests;

/// <summary>
/// The normal scheme list, minus Negotiate. The authentication middleware calls Negotiate on every request (not only
/// when it is the default), and Negotiate refuses to run outside Kestrel, so the test server must not know about it.
/// </summary>
public sealed class WithoutWindowsSignIn : AuthenticationSchemeProvider
{
    public WithoutWindowsSignIn(IOptions<AuthenticationOptions> options)
        : base(options) => RemoveScheme(NegotiateDefaults.AuthenticationScheme);
}
