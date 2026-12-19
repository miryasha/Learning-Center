using System.Globalization;
using System.Windows.Data;

namespace InventoryDesk.App.Converters;

/// <summary>
/// Shows a stored UTC time in the user's local time. Looks only: converters never hold rules.
/// SQLite hands back DateTime with Kind = Unspecified, so the value is marked as UTC before converting.
/// </summary>
[ValueConversion(typeof(DateTime), typeof(DateTime))]
public sealed class UtcToLocalTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is DateTime utc ? DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime() : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException("The time is read-only on screen.");
}
