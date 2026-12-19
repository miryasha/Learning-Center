using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClinicSuite.Data;

/// <summary>Writes DateTime values as they are (UTC) and marks them as UTC when they are read back.</summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
