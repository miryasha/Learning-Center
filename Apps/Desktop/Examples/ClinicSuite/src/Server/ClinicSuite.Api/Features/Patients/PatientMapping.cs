using ClinicSuite.Contracts.Patients;
using ClinicSuite.Domain.Patients;

namespace ClinicSuite.Api.Features.Patients;

public static class PatientMapping
{
    public static PatientDto ToDto(this Patient patient)
    {
        ArgumentNullException.ThrowIfNull(patient);
        return new PatientDto(
            patient.Id, patient.FirstName, patient.LastName, patient.DateOfBirth, patient.Phone,
            Convert.ToBase64String(patient.RowVersion));
    }
}
