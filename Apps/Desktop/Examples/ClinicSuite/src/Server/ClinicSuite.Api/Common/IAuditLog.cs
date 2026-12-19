namespace ClinicSuite.Api.Common;

/// <summary>Writes who did what to which patient record. Health data must be traceable.</summary>
public interface IAuditLog
{
    Task RecordAsync(string action, int? patientId, CancellationToken ct = default);
}
