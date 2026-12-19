using System.ComponentModel.DataAnnotations;

namespace ClinicSuite.Contracts.Patients;

/// <summary>Register a new patient: POST api/patients.</summary>
/// <param name="FirstName">First name (required, at most 100 characters).</param>
/// <param name="LastName">Last name (required, at most 100 characters).</param>
/// <param name="DateOfBirth">Date of birth (not in the future).</param>
/// <param name="Phone">Phone number (optional, at most 30 characters).</param>
public sealed record CreatePatientRequest(
    [Required, StringLength(100)] string FirstName,
    [Required, StringLength(100)] string LastName,
    DateOnly DateOfBirth,
    [StringLength(30)] string Phone);
