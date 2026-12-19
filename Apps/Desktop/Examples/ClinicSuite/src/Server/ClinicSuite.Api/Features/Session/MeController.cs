using ClinicSuite.Api.Common;
using ClinicSuite.Contracts.Session;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSuite.Api.Features.Session;

/// <summary>Who the API sees. The desktop shows it in its header ("Signed in as ...").</summary>
[ApiController]
[Route("api/me")]
[Authorize(Policy = Policies.ClinicStaff)]
public sealed class MeController(ICurrentUser user) : ControllerBase
{
    [HttpGet]
    public CurrentUserDto Get() => new(user.Name, ServerInfo.Version);
}
