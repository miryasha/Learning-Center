using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventoryDesk.App.Navigation;
using InventoryDesk.App.Services;
using InventoryDesk.Core.Common;
using InventoryDesk.Core.Products;

namespace InventoryDesk.App.Products;

/// <summary>
/// The CSV import screen's controller: choose a file, import it with a progress bar and a working Cancel, then list the
/// rows that were not imported. The import itself (and every rule) is in Core; this class only shows what happens.
/// </summary>
public partial class ProductImportViewModel(
    IProductImportService import,
    IFileDialogService files,
    INavigationService navigation) : ObservableObject
{
    public const string CsvFilter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";

    /// <summary>The lines that were not imported, with the reason.</summary>
    public ObservableCollection<ImportProblem> Problems { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private string _filePath = "";

    [ObservableProperty]
    private int _percent;

    [ObservableProperty]
    private string _status = "Choose a CSV file, then press Import.";

    [RelayCommand]
    private void Browse()
    {
        var chosen = files.AskOpenFile(CsvFilter);
        if (chosen is not null)
            FilePath = chosen;
    }

    /// <summary>IncludeCancelCommand: the toolkit also makes ImportCancelCommand, which cancels this token.</summary>
    [RelayCommand(CanExecute = nameof(CanImport), IncludeCancelCommand = true)]
    private async Task ImportAsync(CancellationToken ct)
    {
        Problems.Clear();
        Percent = 0;
        Status = "Importing...";

        var path = FilePath.Trim();
        var progress = new Progress<int>(p => Percent = p);   // created here, so it reports back on the UI thread
        try
        {
            var result = await Task.Run(() => import.ImportAsync(path, progress, ct));   // SQLite's "async" is synchronous
            foreach (var problem in result.Problems)
                Problems.Add(problem);
            Status = Summary(result);
        }
        catch (OperationCanceledException)
        {
            Status = "Import canceled. Products imported before you pressed Cancel are kept.";
        }
        catch (BusinessRuleException ex)
        {
            Status = ex.Message;   // for example: the header line is missing
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = $"Could not read the file: {ex.Message}";
        }
    }

    private bool CanImport() => !string.IsNullOrWhiteSpace(FilePath);

    [RelayCommand]
    private Task BackAsync() => navigation.NavigateTo<ProductListViewModel>().LoadCommand.ExecuteAsync(null);

    private static string Summary(ImportResult result)
    {
        var imported = $"Imported {result.Imported} product{(result.Imported == 1 ? "" : "s")}.";
        return result.Problems.Count switch
        {
            0 => imported,
            1 => imported + " 1 row was not imported (see below).",
            var n => imported + $" {n} rows were not imported (see below).",
        };
    }
}
