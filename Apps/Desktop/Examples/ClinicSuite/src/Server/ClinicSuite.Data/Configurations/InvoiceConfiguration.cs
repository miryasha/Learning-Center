using ClinicSuite.Domain.Billing;
using ClinicSuite.Domain.Patients;
using ClinicSuite.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSuite.Data.Configurations;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        // Money is decimal with a fixed precision: never double, which cannot store 0.10 exactly (module 11).
        builder.Property(i => i.Amount).HasPrecision(18, 2);

        builder.Property(i => i.Number).HasDefaultValueSql($"NEXT VALUE FOR {ClinicDbContext.InvoiceNumberSequence}");
        builder.HasIndex(i => i.Number).IsUnique();

        // One invoice per appointment, enforced by the database too.
        builder.HasIndex(i => i.AppointmentId).IsUnique();
        builder.HasOne<Appointment>().WithMany().HasForeignKey(i => i.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Patient>().WithMany().HasForeignKey(i => i.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}
