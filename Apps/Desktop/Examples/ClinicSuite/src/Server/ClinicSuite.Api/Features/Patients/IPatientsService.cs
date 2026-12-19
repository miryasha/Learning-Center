using ClinicSuite.Contracts.Patients;

namespace ClinicSuite.Api.Features.Patients;

public interface IPatientsService
{
    /// <summary>The patient, or null if there is none with that id. Records an audit entry.</summary>
    Task<PatientDto?> FindAsync(int id, CancellationToken ct = default);

    /// <summary>Patients whose first or last name contains the text (all patients when it is empty), at most 50.</summary>
    Task<IReadOnlyList<PatientDto>> SearchAsync(string? text, CancellationToken ct = default);

    /// <summary>Registers a patient. Throws BusinessRuleException for a duplicate or invalid data.</summary>
    Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct = default);

    /// <summary>Changes the phone number; null if the patient does not exist. Throws if someone saved first.</summary>
    Task<PatientDto?> UpdateContactAsync(int id, UpdatePatientContactRequest request, CancellationToken ct = default);
}
