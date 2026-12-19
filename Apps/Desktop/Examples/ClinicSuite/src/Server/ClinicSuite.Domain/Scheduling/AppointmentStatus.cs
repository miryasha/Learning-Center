namespace ClinicSuite.Domain.Scheduling;

/// <summary>Where an appointment is in its life. An enum, not magic strings or numbers (module 03).</summary>
public enum AppointmentStatus
{
    Booked,
    Completed,
    Cancelled,
}
