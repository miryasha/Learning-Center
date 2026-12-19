namespace InventoryDesk.Core.Common;

/// <summary>The current time, behind an interface so tests can fix it (see FakeClock in the tests).</summary>
public interface IClock
{
    /// <summary>Now, in UTC. Store UTC; convert to local time only on screen.</summary>
    DateTime UtcNow { get; }
}

/// <summary>The real clock the app uses.</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
