using System.Globalization;
using System.Text;
using InventoryDesk.Core.Common;

namespace InventoryDesk.Core.Products;

/// <summary>
/// One line of a product CSV file: <c>Sku,Name,Quantity,ReorderLevel</c>. A value that contains a comma goes in double
/// quotes (<c>"Washer, 8 mm"</c>), and a quote inside quotes is written twice, as spreadsheet programs do.
/// </summary>
public static class ProductLine
{
    /// <summary>The first line of every import file: the column names, in this order.</summary>
    public const string Header = "Sku,Name,Quantity,ReorderLevel";

    /// <summary>True when <paramref name="line"/> holds the column names (any case, spaces around them allowed).</summary>
    public static bool IsHeader(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var names = Split(line).Select(name => name.Trim());
        return string.Equals(string.Join(',', names), Header, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The product on this line, not yet checked against the product rules (the service does that).
    /// Throws <see cref="BusinessRuleException"/>, with a message for the user, when the line cannot be read.
    /// </summary>
    public static Product Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var values = Split(line);
        if (values.Count != 4)
            throw new BusinessRuleException($"Expected 4 values ({Header}) but found {values.Count}.");

        return new Product
        {
            Sku = values[0],
            Name = values[1],
            Quantity = WholeNumber(values[2], "Quantity"),
            ReorderLevel = WholeNumber(values[3], "Reorder level"),
        };
    }

    private static int WholeNumber(string text, string what)
        => int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new BusinessRuleException($"{what} \"{text.Trim()}\" is not a whole number.");

    /// <summary>Splits on the commas that are not inside double quotes.</summary>
    private static List<string> Split(string line)
    {
        var values = new List<string>();
        var value = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes && c == '"' && i + 1 < line.Length && line[i + 1] == '"')
            {
                value.Append('"');   // "" inside quotes is one quote
                i++;
            }
            else if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                values.Add(value.ToString());
                value.Clear();
            }
            else
            {
                value.Append(c);
            }
        }

        values.Add(value.ToString());
        return values;
    }
}
