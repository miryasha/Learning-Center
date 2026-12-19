using ClinicSuite.Contracts.Patients;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Api.Tests;

/// <summary>Every test gets its own patient names and its own day, so tests sharing the database never collide.</summary>
public static class TestData
{
    private static int _day;

    public const int Okafor = 1;
    public const int Weber = 2;
    public const int Room1 = 1;
    public const int Room2 = 2;

    /// <summary>A day nobody else uses: 2031-01-01, then the next day, and so on. 09:00 UTC.</summary>
    public static DateTime NewDay() =>
        new DateTime(2031, 1, 1, 9, 0, 0, DateTimeKind.Utc).AddDays(Interlocked.Increment(ref _day));

    public static CreatePatientRequest NewPatient(string first = "Ana") =>
        new(first, "Test" + Guid.NewGuid().ToString("N")[..8], new DateOnly(1990, 4, 12), "555-0100");

    public static BookAppointmentRequest Booking(int patientId, DateTime startUtc, int doctor = Okafor, int room = Room1, int minutes = 30) =>
        new(patientId, doctor, room, startUtc, minutes, "Check-up");
}
