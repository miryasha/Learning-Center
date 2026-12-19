namespace ClinicSuite.Contracts.Session;

/// <summary>Who the API sees: GET api/me.</summary>
/// <param name="Name">The signed-in user, for example CONTOSO\ana.</param>
/// <param name="ServerVersion">The API's version, so support can see both sides.</param>
public sealed record CurrentUserDto(string Name, string ServerVersion);
