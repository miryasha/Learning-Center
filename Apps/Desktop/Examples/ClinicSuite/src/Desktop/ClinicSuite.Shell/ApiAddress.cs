using Microsoft.Extensions.Configuration;

namespace ClinicSuite.Shell;

/// <summary>Where the ClinicSuite server is. Not a secret: an address, like a web page's.</summary>
public sealed record ApiAddress(Uri BaseUrl)
{
    public static ApiAddress From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var text = configuration["Api:BaseUrl"];
        if (string.IsNullOrWhiteSpace(text) || !Uri.TryCreate(text.EndsWith('/') ? text : text + "/", UriKind.Absolute, out var url))
        {
            throw new InvalidOperationException("Api:BaseUrl in appsettings.json must be the server's address, for example http://localhost:5080/");
        }
        return new ApiAddress(url);
    }
}
