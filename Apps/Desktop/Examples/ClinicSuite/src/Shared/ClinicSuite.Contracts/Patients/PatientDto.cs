namespace ClinicSuite.Contracts.Patients;

/// <summary>A patient, as the API returns it.</summary>
/// <param name="Id">The patient's number.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="DateOfBirth">Date of birth.</param>
/// <param name="Phone">Phone number; may be empty.</param>
/// <param name="Version">The record's version. Send it back unchanged when you update the patient.</param>
public sealed record PatientDto(int Id, string FirstName, string LastName, DateOnly DateOfBirth, string Phone, string Version)
{
    /// <summary>First and last name.</summary>
    public string FullName => $"{FirstName} {LastName}";
}
