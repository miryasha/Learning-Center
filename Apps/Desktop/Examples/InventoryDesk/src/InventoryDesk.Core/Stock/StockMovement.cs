namespace InventoryDesk.Core.Stock;

/// <summary>One change to a product's stock: positive when received, negative when issued. Never edited or deleted.</summary>
public sealed class StockMovement
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    /// <summary>+20 when 20 were received, -5 when 5 were issued.</summary>
    public int Change { get; set; }

    /// <summary>Optional, for example a delivery note or job number. At most <see cref="StockService.NoteMaxLength"/> characters.</summary>
    public string? Note { get; set; }

    /// <summary>When it happened, in UTC. The screen shows local time.</summary>
    public DateTime OccurredAtUtc { get; set; }
}
