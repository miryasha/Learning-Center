using TimeLog.Services;

namespace TimeLog.Tests;

/// <summary>
/// An IClock whose time the test sets: "it is now 09:00", "move on 25 minutes". Tests never wait for real time.
/// It starts on Wednesday 4 March 2026 at 12:00 UTC: the same week (2 to 8 March) in every time zone on Earth.
/// </summary>
public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; private set; } = new(2026, 3, 4, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>"It is now 09:00" (UTC, on the current day).</summary>
    public void ItIsNow(int hour, int minute) => UtcNow = UtcNow.Date.AddHours(hour).AddMinutes(minute);

    /// <summary>"It is now 4 March 2026, 09:00" (UTC).</summary>
    public void ItIsNow(DateTime utc) => UtcNow = DateTime.SpecifyKind(utc, DateTimeKind.Utc);

    /// <summary>"Move on 25 minutes."</summary>
    public void MoveOn(int minutes) => UtcNow = UtcNow.AddMinutes(minutes);
}
