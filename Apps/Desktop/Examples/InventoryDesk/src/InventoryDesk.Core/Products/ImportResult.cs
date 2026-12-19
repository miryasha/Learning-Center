namespace InventoryDesk.Core.Products;

/// <summary>What an import did: how many products were added, and every line that was not, with the reason.</summary>
public sealed record ImportResult(int Imported, IReadOnlyList<ImportProblem> Problems);

/// <summary>A line of the file that was not imported. <paramref name="Line"/> counts from 1, the header included.</summary>
public sealed record ImportProblem(int Line, string Message);
