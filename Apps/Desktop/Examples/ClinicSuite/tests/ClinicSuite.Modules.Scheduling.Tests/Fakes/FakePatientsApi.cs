using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Patients;

namespace ClinicSuite.Modules.Scheduling.Tests.Fakes;

/// <summary>Only what booking uses: find patients by name, or get one by id.</summary>
public sealed class FakePatientsApi : IPatientsApi
{
    public List<PatientDto> Patients { get; } = [];

    public PatientDto Add(string first, string last)
    {
        var patient = new PatientDto(Patients.Count + 1, first, last, new DateOnly(1990, 4, 12), "555-0100", "v1");
        Patients.Add(patient);
        return patient;
    }

    public Task<PatientDto?> GetAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Patients.SingleOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<PatientDto>> SearchAsync(string query, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PatientDto>>(
            Patients.Where(p => p.FullName.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList());

    public Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<PatientDto> UpdateContactAsync(int id, UpdatePatientContactRequest request, CancellationToken ct = default) =>
        throw new NotSupportedException();
}
