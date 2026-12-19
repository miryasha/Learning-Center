using Microsoft.Extensions.Configuration;

namespace ClinicSuite.Shell.Tests;

public sealed class ShellSettingsTests
{
    private static IConfiguration Settings(string? baseUrl) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseUrl"] = baseUrl }).Build();

    [Fact]
    public void The_server_address_gets_its_trailing_slash_so_relative_urls_stay_under_it()
    {
        var address = ApiAddress.From(Settings("http://clinic-server:5080"));

        Assert.Equal("http://clinic-server:5080/", address.BaseUrl.ToString());
        Assert.Equal("http://clinic-server:5080/api/patients", new Uri(address.BaseUrl, "api/patients").ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("clinic server")]
    public void A_missing_or_broken_server_address_stops_the_app_with_a_clear_message(string? baseUrl)
    {
        var error = Assert.Throws<InvalidOperationException>(() => ApiAddress.From(Settings(baseUrl)));

        Assert.StartsWith("Api:BaseUrl in appsettings.json must be the server's address", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Data_dir_on_the_command_line_chooses_where_the_logs_go()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ClinicSuite.Shell.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            var paths = ShellPaths.Resolve(["--data-dir", folder]);

            Assert.Equal(Path.Combine(folder, "logs"), paths.LogsFolder);
            Assert.True(Directory.Exists(paths.LogsFolder));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
