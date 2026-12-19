using ClinicSuite.Data;
using ClinicSuite.Domain.Auditing;

namespace ClinicSuite.Api.Common;

public sealed class AuditLog(ClinicDbContext db, ICurrentUser user, TimeProvider clock) : IAuditLog
{
    public async Task RecordAsync(string action, int? patientId, CancellationToken ct = default)
    {
        db.AuditEntries.Add(new AuditEntry
        {
            AtUtc = clock.GetUtcNow().UtcDateTime,
            UserName = user.Name,
            Action = action,
            PatientId = patientId,
        });
        await db.SaveChangesAsync(ct);
    }
}
