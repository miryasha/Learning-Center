using ClinicSuite.Domain.Patients;
using ClinicSuite.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSuite.Data.Configurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.Property(a => a.Reason).HasMaxLength(Appointment.ReasonMaxLength).IsRequired();

        // Restrict: a patient, doctor or room with appointments cannot be deleted by accident.
        builder.HasOne<Patient>().WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Room>().WithMany().HasForeignKey(a => a.RoomId).OnDelete(DeleteBehavior.Restrict);

        // The double-booking checks and the calendar look up by doctor, room or patient, then time.
        builder.HasIndex(a => new { a.DoctorId, a.StartUtc });
        builder.HasIndex(a => new { a.RoomId, a.StartUtc });
        builder.HasIndex(a => new { a.PatientId, a.StartUtc });
    }
}
