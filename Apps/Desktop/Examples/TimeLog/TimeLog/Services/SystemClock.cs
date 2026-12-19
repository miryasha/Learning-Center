namespace TimeLog.Services;

/// <summary>The real clock the app uses.</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
