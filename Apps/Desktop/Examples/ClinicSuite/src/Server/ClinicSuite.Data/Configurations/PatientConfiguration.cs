using ClinicSuite.Domain.Patients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSuite.Data.Configurations;

public sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.Property(p => p.FirstName).HasMaxLength(Patient.NameMaxLength).IsRequired();
        builder.Property(p => p.LastName).HasMaxLength(Patient.NameMaxLength).IsRequired();
        builder.Property(p => p.Phone).HasMaxLength(Patient.PhoneMaxLength).IsRequired();

        // SQL Server rowversion: the server changes it on every update. EF Core compares it on save and throws
        // DbUpdateConcurrencyException when someone else saved first (module 11).
        builder.Property(p => p.RowVersion).IsRowVersion();

        // Search by name, and the duplicate check (same name and date of birth), use this index.
        builder.HasIndex(p => new { p.LastName, p.FirstName, p.DateOfBirth });
    }
}
