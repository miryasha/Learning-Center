using ClinicSuite.Api.Common;
using ClinicSuite.Contracts.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSuite.Api.Features.Scheduling;

/// <summary>The lists the booking screen offers: doctors and rooms (seeded by the migrations).</summary>
[ApiController]
[Route("api")]
[Authorize(Policy = Policies.ClinicStaff)]
public sealed class ReferenceDataController(IAppointmentsService appointments) : ControllerBase
{
    [HttpGet("doctors")]
    public Task<IReadOnlyList<DoctorDto>> Doctors(CancellationToken ct) => appointments.DoctorsAsync(ct);

    [HttpGet("rooms")]
    public Task<IReadOnlyList<RoomDto>> Rooms(CancellationToken ct) => appointments.RoomsAsync(ct);
}
