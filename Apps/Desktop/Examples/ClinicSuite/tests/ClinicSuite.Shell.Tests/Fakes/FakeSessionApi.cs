using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Session;

namespace ClinicSuite.Shell.Tests.Fakes;

/// <summary>The server's "who am I?" answer, or the failure to reach it.</summary>
public sealed class FakeSessionApi : ISessionApi
{
    public CurrentUserDto User { get; set; } = new(@"CONTOSO\ana", "1.0.0");

    public ApiException? FailWith { get; set; }

    public Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken ct = default) =>
        FailWith is null ? Task.FromResult(User) : Task.FromException<CurrentUserDto>(FailWith);
}
