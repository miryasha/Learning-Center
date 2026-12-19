using ClinicSuite.Api.Common;
using ClinicSuite.Contracts.Patients;
using ClinicSuite.Domain;
using ClinicSuite.Domain.Patients;

namespace ClinicSuite.Api.Features.Patients;

/// <summary>The rules for patients: duplicate checks and audit entries. The entity checks its own fields.</summary>
public sealed class PatientsService(IPatientsRepository patients, IAuditLog audit, TimeProvider clock) : IPatientsService
{
    public const int SearchLimit = 50;

    public async Task<PatientDto?> FindAsync(int id, CancellationToken ct = default)
    {
        var patient = await patients.FindAsync(id, ct);
        if (patient is not null)
        {
            await audit.RecordAsync("Viewed patient", id, ct);
        }
        return patient;
    }

    public Task<IReadOnlyList<PatientDto>> SearchAsync(string? text, CancellationToken ct = default) =>
        patients.SearchAsync((text ?? "").Trim(), SearchLimit, ct);

    public async Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var patient = Patient.Register(request.FirstName, request.LastName, request.DateOfBirth, request.Phone, today);

        if (await patients.ExistsAsync(patient.FirstName, patient.LastName, patient.DateOfBirth, ct))
        {
            throw new BusinessRuleException(
                $"{patient.FullName}, born {patient.DateOfBirth:yyyy-MM-dd}, is already registered. Search for them instead.");
        }

        patients.Add(patient);
        await patients.SaveAsync(ct);
        await audit.RecordAsync("Registered patient", patient.Id, ct);
        return patient.ToDto();
    }

    public async Task<PatientDto?> UpdateContactAsync(int id, UpdatePatientContactRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var patient = await patients.GetForUpdateAsync(id, request.Version, ct);
        if (patient is null)
        {
            return null;
        }
        patient.ChangePhone(request.Phone);
        await patients.SaveAsync(ct);
        await audit.RecordAsync("Changed contact details", id, ct);
        return patient.ToDto();
    }
}
