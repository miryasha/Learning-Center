using System.ComponentModel.DataAnnotations;

namespace ClinicSuite.Contracts.Scheduling;

/// <summary>Book an appointment: POST api/appointments.</summary>
/// <param name="PatientId">The patient.</param>
/// <param name="DoctorId">The doctor.</param>
/// <param name="RoomId">The room.</param>
/// <param name="StartUtc">When it starts, in UTC.</param>
/// <param name="Minutes">How long it lasts (5 to 240).</param>
/// <param name="Reason">Why the patient comes (optional, at most 200 characters).</param>
public sealed record BookAppointmentRequest(
    int PatientId,
    int DoctorId,
    int RoomId,
    DateTime StartUtc,
    [Range(5, 240)] int Minutes,
    [StringLength(200)] string Reason);
