using ClinicSuite.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSuite.Data.Configurations;

/// <summary>Reference data, seeded by the migrations with HasData (see DoctorConfiguration).</summary>
public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.Property(r => r.Name).HasMaxLength(50).IsRequired();
        builder.HasData(
            new Room { Id = 1, Name = "Room 1" },
            new Room { Id = 2, Name = "Room 2" },
            new Room { Id = 3, Name = "Room 3" });
    }
}
