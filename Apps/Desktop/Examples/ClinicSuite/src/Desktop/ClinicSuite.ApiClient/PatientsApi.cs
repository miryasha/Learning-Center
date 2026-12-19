using ClinicSuite.Contracts.Patients;

namespace ClinicSuite.ApiClient;

public sealed class PatientsApi(HttpClient http) : ApiClientBase(http), IPatientsApi
{
    public Task<PatientDto?> GetAsync(int id, CancellationToken ct = default) =>
        GetOrNullAsync<PatientDto>($"api/patients/{id}", ct);

    public async Task<IReadOnlyList<PatientDto>> SearchAsync(string query, CancellationToken ct = default) =>
        await GetAsync<List<PatientDto>>($"api/patients?query={Uri.EscapeDataString(query ?? "")}", ct);

    public Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct = default) =>
        PostAsync<CreatePatientRequest, PatientDto>("api/patients", request, ct);

    public Task<PatientDto> UpdateContactAsync(int id, UpdatePatientContactRequest request, CancellationToken ct = default) =>
        PutAsync<UpdatePatientContactRequest, PatientDto>($"api/patients/{id}/contact", request, ct);
}
