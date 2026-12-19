namespace ClinicSuite.Contracts.Scheduling;

/// <summary>An appointment, with the names the screens show.</summary>
/// <param name="Id">The appointment's number.</param>
/// <param name="PatientId">The patient.</param>
/// <param name="PatientName">The patient's full name.</param>
/// <param name="DoctorId">The doctor.</param>
/// <param name="DoctorName">The doctor's name.</param>
/// <param name="RoomId">The room.</param>
/// <param name="RoomName">The room's name.</param>
/// <param name="StartUtc">When it starts, in UTC (the desktop shows local time).</param>
/// <param name="EndUtc">When it ends, in UTC.</param>
/// <param name="Reason">Why the patient comes.</param>
/// <param name="Status">Booked, completed or cancelled.</param>
public sealed record AppointmentDto(
    int Id,
    int PatientId,
    string PatientName,
    int DoctorId,
    string DoctorName,
    int RoomId,
    string RoomName,
    DateTime StartUtc,
    DateTime EndUtc,
    string Reason,
    AppointmentStatus Status);
