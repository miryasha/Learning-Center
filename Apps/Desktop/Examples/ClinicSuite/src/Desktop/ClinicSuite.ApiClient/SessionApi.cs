using ClinicSuite.Contracts.Session;

namespace ClinicSuite.ApiClient;

public sealed class SessionApi(HttpClient http) : ApiClientBase(http), ISessionApi
{
    public Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken ct = default) => GetAsync<CurrentUserDto>("api/me", ct);
}
