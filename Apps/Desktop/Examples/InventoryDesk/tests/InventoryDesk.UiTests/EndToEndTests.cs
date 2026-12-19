using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit.Sdk;

[assembly: CollectionBehavior(DisableTestParallelization = true)]   // one desktop: one app at a time

namespace InventoryDesk.UiTests;

/// <summary>
/// The whole app, as a user meets it: real window, real database file, real log. Each test gets an empty data folder.
/// If a test fails, a screenshot is saved in that folder and the path is in the failure message.
/// </summary>
[Trait("Category", "UI")]
public sealed class EndToEndTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "InventoryDesk.UiTests", Guid.NewGuid().ToString("N"));
    private bool _keepFolder;

    public void Dispose()
    {
        if (_keepFolder)
            return;   // a test failed: its screenshot, database and log stay for whoever reads the failure
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Left behind on purpose if the app still holds a file; it is in %TEMP%.
        }
    }

    [Fact]
    public void A_user_can_add_products_find_them_and_move_stock()
    {
        using var app = new AppSession(_folder);
        try
        {
            Assert.StartsWith("InventoryDesk ", app.Window.Title, StringComparison.Ordinal);
            app.WaitForText("Summary", "0 products, 0 low on stock");
            app.WaitForTextStartingWith("Status", "Daily backup saved to ");   // the first start of the day makes a copy

            // Add a product. Save stays off until there is a name; the SKU is stored trimmed and in upper case.
            app.Click("NewProduct");
            app.WaitForText("EditorTitle", "New product");
            Assert.False(app.IsEnabled("Save"));
            app.Type("Name", "Hex bolt M8");
            app.Type("Sku", "  ab-100 ");
            app.Type("Quantity", "240");
            app.Type("ReorderLevel", "50");
            Assert.True(app.IsEnabled("Save"));
            app.Snap("01-new-product");
            app.Click("Save");
            app.WaitForText("Summary", "1 product, 0 low on stock");
            Assert.NotNull(app.Window.FindFirstDescendant(cf => cf.ByName("AB-100")));

            // A broken rule shows its message and keeps the user on the editor.
            app.Click("NewProduct");
            app.Type("Name", "Washer 8 mm");
            app.Type("Sku", "AB-100");
            app.Type("Quantity", "12");
            app.Type("ReorderLevel", "40");
            app.Click("Save");
            app.WaitForText("Error", "SKU AB-100 is already used.");
            app.Snap("02-rule-broken");
            app.Type("Sku", "AB-220");
            app.Click("Save");
            app.WaitForText("Summary", "2 products, 1 low on stock");
            app.Snap("03-list-with-low-stock");

            // Search and filter.
            app.Type("Search", "washer");
            app.WaitForText("Summary", "1 product, 1 low on stock");
            app.Type("Search", "");
            app.SetChecked("LowStockOnly", true);
            app.WaitForText("Summary", "1 product, 1 low on stock");

            // Issue too many (refused), then receive a delivery.
            app.SelectRow("ProductsGrid", 0);
            app.Click("Stock");
            app.WaitForText("OnHand", "12");
            app.Type("Amount", "13");
            app.Click("Issue");
            app.WaitForText("Error", "Only 12 of AB-220 on hand: you cannot issue 13.");
            app.Snap("04-issue-refused");
            app.Type("Amount", "100");
            app.Type("Note", "Delivery 7781");
            app.Click("Receive");
            app.WaitForText("OnHand", "112");
            app.WaitForText("Message", "Received 100. On hand: 112.");
            app.Snap("05-stock-received");

            // Back on the list: Low stock only is still on (remembered in usersettings.json), and nothing is low any more.
            app.Click("Back");
            Assert.True(app.IsChecked("LowStockOnly"));
            app.WaitForText("Summary", "0 products, 0 low on stock");
            app.SetChecked("LowStockOnly", false);
            app.WaitForText("Summary", "2 products, 0 low on stock");

            // Back up now writes a copy to the backups folder.
            app.Click("BackUpNow");
            var backedUp = FlaUI.Core.Tools.Retry.WhileFalse(
                () => app.TextOf("Status").StartsWith("Backed up to", StringComparison.Ordinal), TimeSpan.FromSeconds(10)).Result;
            Assert.True(backedUp, "Status: " + app.TextOf("Status"));
            app.Snap("06-backed-up");

            // Import the README's sample file: three good rows, and two refused with the reason (a word for a number, a SKU in use).
            app.Click("ImportProducts");
            app.WaitForText("ImportStatus", "Choose a CSV file, then press Import.");
            Assert.False(app.IsEnabled("StartImport"));
            app.Type("ImportFile", AppSession.SampleCsvPath());
            app.Click("StartImport");
            app.WaitForText("ImportStatus", "Imported 3 products. 2 rows were not imported (see below).");
            Assert.Equal(2, app.Rows("ProblemsGrid").Length);
            app.Snap("07-import-result");
            app.Click("Back");
            app.WaitForText("Summary", "5 products, 1 low on stock");

            // Restore the Back up now copy: a question first, then the data is as it was before the import.
            app.Click("RestoreFromBackup");
            var backups = app.Rows("BackupsGrid");
            Assert.Equal(2, backups.Length);   // the daily one made at the first start, and Back up now
            Assert.NotNull(backups[0].FindFirstDescendant(cf => cf.ByName("Back up now")));   // newest first
            app.SelectRow("BackupsGrid", 0);
            app.Snap("08-restore-choose");
            app.Click("RestoreSelected");
            app.Answer("Restore from backup", yes: true);
            app.WaitForTextStartingWith("Message", "Restored the backup from ");
            Assert.Equal(3, app.Rows("BackupsGrid").Length);   // plus the copy made just before the restore
            app.Snap("09-restored");
            app.Click("Back");
            app.WaitForText("Summary", "2 products, 0 low on stock");

            app.CloseAndWait();
        }
        catch (Exception ex)
        {
            throw Failed(app, ex);
        }

        // The files a support person would look for.
        Assert.True(File.Exists(Path.Combine(_folder, "inventory.db")));
        Assert.True(File.Exists(Path.Combine(_folder, "usersettings.json")));
        var backupNames = Directory.GetFiles(Path.Combine(_folder, "backups"), "inventory-*.db").Select(Path.GetFileName).ToList();
        Assert.Equal(3, backupNames.Count);
        Assert.Single(backupNames, n => n!.EndsWith("-daily.db", StringComparison.Ordinal));
        Assert.Single(backupNames, n => n!.EndsWith("-manual.db", StringComparison.Ordinal));
        Assert.Single(backupNames, n => n!.EndsWith("-before-restore.db", StringComparison.Ordinal));
        var log = File.ReadAllText(Directory.GetFiles(Path.Combine(_folder, "logs"), "*.log").Single());
        Assert.Contains("InventoryDesk 1.0.0 starting", log, StringComparison.Ordinal);
    }

    [Fact]
    public void Products_are_still_there_after_a_restart()
    {
        using (var first = new AppSession(_folder))
        {
            try
            {
                first.WaitForText("Summary", "0 products, 0 low on stock");
                first.Click("NewProduct");
                first.Type("Name", "Fuse 10 A");
                first.Type("Sku", "EF-007");
                first.Type("Quantity", "5");
                first.Type("ReorderLevel", "5");
                first.Click("Save");
                first.WaitForText("Summary", "1 product, 1 low on stock");
                first.SetChecked("LowStockOnly", true);
                first.WaitForText("Summary", "1 product, 1 low on stock");
                first.CloseAndWait();
            }
            catch (Exception ex)
            {
                throw Failed(first, ex);
            }
        }

        using var second = new AppSession(_folder);
        try
        {
            second.WaitForText("Summary", "1 product, 1 low on stock");
            Assert.True(second.IsChecked("LowStockOnly"));   // the filter the user left on
            second.CloseAndWait();
        }
        catch (Exception ex)
        {
            throw Failed(second, ex);
        }
    }

    [Fact]
    public void A_second_copy_on_the_same_data_says_it_is_already_open_and_closes()
    {
        using var first = new AppSession(_folder);
        first.WaitForText("Summary", "0 products, 0 low on stock");

        // The second copy shows only a message box, so that is the window the session finds.
        using var second = new AppSession(_folder);
        Assert.Equal("InventoryDesk", second.Window.Title);
        Assert.NotNull(second.Window.FindFirstDescendant(cf => cf.ByName("InventoryDesk is already open.")));
        var ok = second.Window.FindFirstDescendant(cf => cf.ByControlType(ControlType.Button));
        Assert.NotNull(ok);
        ok.AsButton().Invoke();
        second.WaitForExit();

        Assert.False(first.HasExited);   // the first copy is untouched
        first.WaitForText("Summary", "0 products, 0 low on stock");
        first.CloseAndWait();
    }

    /// <summary>
    /// Keeps the data folder (database, log) and puts a screenshot's path in the failure message. xUnit does not show
    /// what a test writes to the console, so the message is the one place a reader is sure to look.
    /// </summary>
    private XunitException Failed(AppSession app, Exception ex)
    {
        _keepFolder = true;
        var picture = app.HasExited ? "none (the app had already closed)" : app.Screenshot("failure");
        return new XunitException($"{ex.Message}{Environment.NewLine}Screenshot: {picture}{Environment.NewLine}Data folder and log: {_folder}", ex);
    }
}
