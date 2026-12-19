using System.Globalization;
using System.Windows.Data;

namespace ClinicSuite.Shared.UI.Converters;

/// <summary>Shows a UTC time in the user's own time zone. Stored in UTC, shown in local time (module 11).</summary>
[ValueConversion(typeof(DateTime), typeof(string))]
public sealed class UtcToLocalTimeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DateTime utc)
        {
            return "";
        }
        var local = DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
        return local.ToString(parameter as string ?? "g", culture);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Times are shown, not edited, through this converter.");
}
