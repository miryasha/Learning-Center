namespace ClinicSuite.Domain.Auditing;

/// <summary>Who did what to which patient record, and when. Health data must be traceable.</summary>
public sealed class AuditEntry
{
    public const int UserMaxLength = 256;
    public const int ActionMaxLength = 100;

    public long Id { get; init; }
    public DateTime AtUtc { get; init; }
    public string UserName { get; init; } = "";
    public string Action { get; init; } = "";
    public int? PatientId { get; init; }
}
