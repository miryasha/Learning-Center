using System.Globalization;

namespace TimeLog.ViewModels;

/// <summary>How a length of time is written on screen: hours and minutes, "2:05", even past 24 hours ("26:15").</summary>
public static class Duration
{
    public static string ToText(TimeSpan time)
        => string.Create(CultureInfo.InvariantCulture, $"{(int)time.TotalHours}:{time.Minutes:00}");

    /// <summary>With seconds, for the running timer: "0:12:31".</summary>
    public static string ToClockText(TimeSpan time)
        => string.Create(CultureInfo.InvariantCulture, $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}");
}
