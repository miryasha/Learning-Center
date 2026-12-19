namespace ClinicSuite.Contracts.Scheduling;

/// <summary>A consulting room.</summary>
/// <param name="Id">The room's number.</param>
/// <param name="Name">The room's name.</param>
public sealed record RoomDto(int Id, string Name);
