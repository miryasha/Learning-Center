using ClinicSuite.Api.Common;
using ClinicSuite.Contracts.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSuite.Api.Features.Scheduling;

[ApiController]
[Route("api/appointments")]
[Authorize(Policy = Policies.ClinicStaff)]
public sealed class AppointmentsController(IAppointmentsService appointments) : ControllerBase
{
    private const int LongestRangeDays = 31;

    /// <summary>GET api/appointments?fromUtc=...&amp;toUtc=... (a calendar) or ?patientId=5 (a patient's history).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> List(
        [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] int? patientId, CancellationToken ct)
    {
        if (patientId is int id)
        {
            return Ok(await appointments.ListForPatientAsync(id, ct));
        }
        if (fromUtc is not DateTime from || toUtc is not DateTime to || to <= from || (to - from).TotalDays > LongestRangeDays)
        {
            ModelState.AddModelError("range", $"Give patientId, or fromUtc and toUtc (after fromUtc, at most {LongestRangeDays} days apart).");
            return ValidationProblem(ModelState);
        }
        return Ok(await appointments.ListAsync(UtcTime.Normalize(from), UtcTime.Normalize(to), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> Get(int id, CancellationToken ct)
    {
        var appointment = await appointments.FindAsync(id, ct);
        return appointment is null ? NotFound() : appointment;
    }

    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Book(BookAppointmentRequest request, CancellationToken ct)
    {
        var appointment = await appointments.BookAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = appointment.Id }, appointment);
    }

    [HttpPost("{id:int}/complete")]
    public async Task<IActionResult> Complete(int id, CancellationToken ct) =>
        await appointments.CompleteAsync(id, ct) ? NoContent() : NotFound();

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        await appointments.CancelAsync(id, ct) ? NoContent() : NotFound();
}
