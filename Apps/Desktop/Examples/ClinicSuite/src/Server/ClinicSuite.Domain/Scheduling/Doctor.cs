namespace ClinicSuite.Domain.Scheduling;

/// <summary>Reference data: the doctors who see patients. Seeded by a migration (HasData).</summary>
public sealed class Doctor
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Specialty { get; init; } = "";
}
