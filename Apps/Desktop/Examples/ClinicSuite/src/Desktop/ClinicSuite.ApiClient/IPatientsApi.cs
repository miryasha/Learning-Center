using ClinicSuite.Contracts.Patients;

namespace ClinicSuite.ApiClient;

/// <summary>The Patients endpoints. Every method throws <see cref="ApiException"/> with a message for the user.</summary>
public interface IPatientsApi
{
    Task<PatientDto?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<PatientDto>> SearchAsync(string query, CancellationToken ct = default);
    Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct = default);
    Task<PatientDto> UpdateContactAsync(int id, UpdatePatientContactRequest request, CancellationToken ct = default);
}
