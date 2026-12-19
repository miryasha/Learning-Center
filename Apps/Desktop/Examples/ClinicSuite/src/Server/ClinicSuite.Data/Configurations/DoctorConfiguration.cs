using ClinicSuite.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSuite.Data.Configurations;

/// <summary>
/// Reference data declared with HasData becomes part of the migrations (module 12): every database, from a developer's
/// LocalDB to production, gets the same rows. To add a doctor: add a line, then "dotnet ef migrations add AddDoctorX".
/// </summary>
public sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.Property(d => d.Name).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Specialty).HasMaxLength(100).IsRequired();
        builder.HasData(
            new Doctor { Id = 1, Name = "Dr. Amara Okafor", Specialty = "General practice" },
            new Doctor { Id = 2, Name = "Dr. Lukas Weber", Specialty = "Pediatrics" },
            new Doctor { Id = 3, Name = "Dr. Mei Tanaka", Specialty = "Dermatology" });
    }
}
