using ClinicSuite.Contracts.Patients;
using ClinicSuite.Domain.Patients;

namespace ClinicSuite.Api.Features.Patients;

public interface IPatientsRepository
{
    Task<PatientDto?> FindAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<PatientDto>> SearchAsync(string text, int take, CancellationToken ct = default);
    Task<bool> ExistsAsync(string firstName, string lastName, DateOnly dateOfBirth, CancellationToken ct = default);

    /// <summary>The patient, tracked for an update, expecting the given version; null if there is none.</summary>
    Task<Patient?> GetForUpdateAsync(int id, string expectedVersion, CancellationToken ct = default);

    void Add(Patient patient);

    /// <summary>Saves. Throws BusinessRuleException when someone else saved the same patient first.</summary>
    Task SaveAsync(CancellationToken ct = default);
}
