using System.Globalization;
using InventoryDesk.App.Converters;
using InventoryDesk.Core.Backups;

namespace InventoryDesk.Tests.Backups;

/// <summary>The restore list's "Why" column: every reason the app writes reads as plain words.</summary>
public sealed class BackupReasonConverterTests
{
    private readonly BackupReasonConverter _converter = new();

    [Theory]
    [InlineData(BackupReasons.Manual, "Back up now")]
    [InlineData(BackupReasons.Daily, "Daily, at start-up")]
    [InlineData(BackupReasons.BeforeMigration, "Before an update")]
    [InlineData(BackupReasons.BeforeRestore, "Before a restore")]
    [InlineData("", "Backup from version 1.0")]
    [InlineData("something-new", "something-new")]
    public void Each_reason_reads_as_plain_words(string reason, string shown)
        => Assert.Equal(shown, _converter.Convert(reason, typeof(string), null!, CultureInfo.InvariantCulture));
}
