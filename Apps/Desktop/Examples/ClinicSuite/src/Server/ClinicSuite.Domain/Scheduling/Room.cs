namespace ClinicSuite.Domain.Scheduling;

/// <summary>Reference data: the consulting rooms. Seeded by a migration (HasData).</summary>
public sealed class Room
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
}
