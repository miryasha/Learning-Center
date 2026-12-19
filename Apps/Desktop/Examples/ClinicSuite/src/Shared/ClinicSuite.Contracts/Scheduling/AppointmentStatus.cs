namespace ClinicSuite.Contracts.Scheduling;

/// <summary>
/// Where an appointment is in its life. The server's Domain has its own enum: the contract is the public promise and
/// changes slowly; the Domain may change inside the server without breaking installed desktops.
/// </summary>
public enum AppointmentStatus
{
    /// <summary>Booked and still to come (or not yet marked as done).</summary>
    Booked,

    /// <summary>The patient was seen.</summary>
    Completed,

    /// <summary>Cancelled; it no longer blocks the doctor or the room.</summary>
    Cancelled,
}
