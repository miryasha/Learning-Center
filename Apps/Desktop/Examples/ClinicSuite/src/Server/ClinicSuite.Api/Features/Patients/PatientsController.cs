using ClinicSuite.Api.Common;
using ClinicSuite.Contracts.Patients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicSuite.Api.Features.Patients;

/// <summary>
/// A real Controller. It owns the HTTP side: routes, who may call ([Authorize]), status codes. It passes the work to the
/// service. A broken rule becomes 409 Conflict in BusinessRuleExceptionHandler, so there is no try/catch here.
/// </summary>
[ApiController]
[Route("api/patients")]
[Authorize(Policy = Policies.ClinicStaff)]
public sealed class PatientsController(IPatientsService patients) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PatientDto>> Get(int id, CancellationToken ct)
    {
        var patient = await patients.FindAsync(id, ct);
        return patient is null ? NotFound() : patient;
    }

    [HttpGet]
    public async Task<IReadOnlyList<PatientDto>> Search([FromQuery] string? query, CancellationToken ct) =>
        await patients.SearchAsync(query, ct);

    [HttpPost]
    public async Task<ActionResult<PatientDto>> Create(CreatePatientRequest request, CancellationToken ct)
    {
        var patient = await patients.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = patient.Id }, patient);
    }

    [HttpPut("{id:int}/contact")]
    public async Task<ActionResult<PatientDto>> UpdateContact(int id, UpdatePatientContactRequest request, CancellationToken ct)
    {
        var patient = await patients.UpdateContactAsync(id, request, ct);
        return patient is null ? NotFound() : patient;
    }
}
