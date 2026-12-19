using ClinicSuite.Domain.Auditing;
using ClinicSuite.Domain.Billing;
using ClinicSuite.Domain.Patients;
using ClinicSuite.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Data;

public sealed class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
    public const string InvoiceNumberSequence = "InvoiceNumbers";

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Invoice numbers come from a SQL Server sequence: unique even when two people invoice at the same moment.
        modelBuilder.HasSequence<int>(InvoiceNumberSequence).StartsAt(1001);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Times are stored in UTC. SQL Server does not keep DateTime.Kind, so mark every value read back as UTC.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();

        // Enums are stored as their names ("Booked"), so the table reads well in a query and survives reordering.
        configurationBuilder.Properties<AppointmentStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<PaymentMethod>().HaveConversion<string>().HaveMaxLength(20);
    }
}
