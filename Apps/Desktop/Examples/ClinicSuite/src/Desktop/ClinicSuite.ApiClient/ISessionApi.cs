using ClinicSuite.Contracts.Session;

namespace ClinicSuite.ApiClient;

/// <summary>Who the server sees. Also the first call at startup: it proves the server is reachable.</summary>
public interface ISessionApi
{
    Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken ct = default);
}
