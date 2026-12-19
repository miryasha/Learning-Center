using InventoryDesk.Core.Common;

namespace InventoryDesk.Tests.Fakes;

/// <summary>A clock that says whatever the test sets, so times in assertions are exact.</summary>
public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 3, 2, 9, 30, 0, DateTimeKind.Utc);
}
