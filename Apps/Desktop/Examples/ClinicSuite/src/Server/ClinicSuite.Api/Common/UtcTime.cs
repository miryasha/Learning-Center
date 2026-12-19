namespace ClinicSuite.Api.Common;

public static class UtcTime
{
    /// <summary>Times arrive from JSON or a query string with different Kinds. Treat them all as UTC, once, here.</summary>
    public static DateTime Normalize(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
