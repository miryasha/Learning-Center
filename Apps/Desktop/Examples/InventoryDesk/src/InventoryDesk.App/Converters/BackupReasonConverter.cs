using System.Globalization;
using System.Windows.Data;
using InventoryDesk.Core.Backups;

namespace InventoryDesk.App.Converters;

/// <summary>
/// Shows why a backup was made in the user's words: "before-migration" reads "Before an update".
/// Looks only: converters never hold rules.
/// </summary>
[ValueConversion(typeof(string), typeof(string))]
public sealed class BackupReasonConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        BackupReasons.Manual => "Back up now",
        BackupReasons.Daily => "Daily, at start-up",
        BackupReasons.BeforeMigration => "Before an update",
        BackupReasons.BeforeRestore => "Before a restore",
        "" => "Backup from version 1.0",
        _ => value,
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException("The reason is read-only on screen.");
}
