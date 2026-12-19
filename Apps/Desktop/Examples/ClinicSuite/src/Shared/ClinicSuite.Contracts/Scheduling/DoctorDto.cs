namespace ClinicSuite.Contracts.Scheduling;

/// <summary>A doctor who can be booked.</summary>
/// <param name="Id">The doctor's number.</param>
/// <param name="Name">The doctor's name.</param>
/// <param name="Specialty">What the doctor does.</param>
public sealed record DoctorDto(int Id, string Name, string Specialty);
