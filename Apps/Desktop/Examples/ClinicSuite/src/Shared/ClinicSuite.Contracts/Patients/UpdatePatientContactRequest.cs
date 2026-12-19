using System.ComponentModel.DataAnnotations;

namespace ClinicSuite.Contracts.Patients;

/// <summary>Change a patient's phone number: PUT api/patients/{id}/contact.</summary>
/// <param name="Phone">The new phone number (at most 30 characters).</param>
/// <param name="Version">The version you loaded. If someone saved the patient since, the API answers 409 Conflict.</param>
public sealed record UpdatePatientContactRequest([StringLength(30)] string Phone, [Required] string Version);
