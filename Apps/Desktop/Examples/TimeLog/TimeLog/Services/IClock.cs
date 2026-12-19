namespace TimeLog.Services;

/// <summary>"What time is it?" behind an interface, so tests can freeze time instead of waiting for it (see FakeClock).</summary>
public interface IClock
{
    /// <summary>Now, in UTC. Store UTC; convert to local time only on screen.</summary>
    DateTime UtcNow { get; }
}
