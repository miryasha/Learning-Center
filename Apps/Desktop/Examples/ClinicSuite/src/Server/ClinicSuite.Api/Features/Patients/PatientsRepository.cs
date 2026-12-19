using ClinicSuite.Contracts.Patients;
using ClinicSuite.Data;
using ClinicSuite.Domain;
using ClinicSuite.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Api.Features.Patients;

/// <summary>EF Core queries for patients. Reads go straight into DTOs (no tracking); writes load the entity.</summary>
public sealed class PatientsRepository(ClinicDbContext db) : IPatientsRepository
{
    public async Task<PatientDto?> FindAsync(int id, CancellationToken ct = default)
    {
        var patient = await db.Patients.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        return patient?.ToDto();
    }

    public async Task<IReadOnlyList<PatientDto>> SearchAsync(string text, int take, CancellationToken ct = default)
    {
        var query = db.Patients.AsNoTracking();
        if (text.Length > 0)
        {
            // Parameterized LIKE; the user's % and _ are escaped so they match themselves (module 11).
            var pattern = "%" + text.Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal) + "%";
            query = query.Where(p => EF.Functions.Like(p.FirstName, pattern, "\\") || EF.Functions.Like(p.LastName, pattern, "\\"));
        }
        var found = await query.OrderBy(p => p.LastName).ThenBy(p => p.FirstName).Take(take).ToListAsync(ct);
        return found.ConvertAll(p => p.ToDto());
    }

    // SQL Server's default collation ignores case, so "ana lopez" finds "Ana Lopez".
    public Task<bool> ExistsAsync(string firstName, string lastName, DateOnly dateOfBirth, CancellationToken ct = default) =>
        db.Patients.AnyAsync(p => p.FirstName == firstName && p.LastName == lastName && p.DateOfBirth == dateOfBirth, ct);

    public async Task<Patient?> GetForUpdateAsync(int id, string expectedVersion, CancellationToken ct = default)
    {
        var patient = await db.Patients.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (patient is null)
        {
            return null;
        }
        // Compare against the version the user loaded, not the one just read: if they differ, SaveChanges throws.
        db.Entry(patient).Property(p => p.RowVersion).OriginalValue = ParseVersion(expectedVersion);
        return patient;
    }

    public void Add(Patient patient) => db.Patients.Add(patient);

    public async Task SaveAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new BusinessRuleException(
                "Someone else changed this patient after you opened it. Reload the patient, then make your change again.", ex);
        }
    }

    private static byte[] ParseVersion(string version)
    {
        try
        {
            return Convert.FromBase64String(version);
        }
        catch (FormatException ex)
        {
            throw new BusinessRuleException("The patient's version is not valid. Reload the patient and try again.", ex);
        }
    }
}
