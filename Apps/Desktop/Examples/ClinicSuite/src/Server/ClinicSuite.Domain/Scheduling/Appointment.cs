namespace ClinicSuite.Domain.Scheduling;

/// <summary>A patient's visit to a doctor, in a room, at a time. Times are stored in UTC and shown in local time.</summary>
public sealed class Appointment
{
    public const int ReasonMaxLength = 200;
    public const int ShortestMinutes = 5;
    public const int LongestMinutes = 240;

    private Appointment() { } // for EF Core

    public int Id { get; private set; }
    public int PatientId { get; private set; }
    public int DoctorId { get; private set; }
    public int RoomId { get; private set; }
    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }
    public string Reason { get; private set; } = "";
    public AppointmentStatus Status { get; private set; }

    public static Appointment Book(int patientId, int doctorId, int roomId, DateTime startUtc, DateTime endUtc, string reason)
    {
        if (startUtc.Kind != DateTimeKind.Utc || endUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Appointment times must be UTC.");
        }
        if (endUtc <= startUtc)
        {
            throw new BusinessRuleException("An appointment must end after it starts.");
        }
        var minutes = (endUtc - startUtc).TotalMinutes;
        if (minutes < ShortestMinutes || minutes > LongestMinutes)
        {
            throw new BusinessRuleException($"An appointment lasts from {ShortestMinutes} to {LongestMinutes} minutes.");
        }
        var trimmed = (reason ?? "").Trim();
        if (trimmed.Length > ReasonMaxLength)
        {
            throw new BusinessRuleException($"The reason can have at most {ReasonMaxLength} characters.");
        }
        return new Appointment
        {
            PatientId = patientId,
            DoctorId = doctorId,
            RoomId = roomId,
            StartUtc = startUtc,
            EndUtc = endUtc,
            Reason = trimmed,
            Status = AppointmentStatus.Booked,
        };
    }

    /// <summary>True when this appointment still blocks its doctor and room during the given time.</summary>
    public bool Blocks(DateTime startUtc, DateTime endUtc) =>
        Status != AppointmentStatus.Cancelled && StartUtc < endUtc && startUtc < EndUtc;

    public void Complete()
    {
        if (Status != AppointmentStatus.Booked)
        {
            throw new BusinessRuleException($"Only a booked appointment can be completed. This one is {Status.ToString().ToLowerInvariant()}.");
        }
        Status = AppointmentStatus.Completed;
    }

    public void Cancel()
    {
        if (Status == AppointmentStatus.Completed)
        {
            throw new BusinessRuleException("A completed appointment cannot be cancelled.");
        }
        Status = AppointmentStatus.Cancelled;
    }
}
