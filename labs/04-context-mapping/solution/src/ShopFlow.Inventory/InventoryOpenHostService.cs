using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Inventory;

/// <summary>
/// Inventory's Open Host Service: translates the internal model into the Published Language.
/// The Inventory team can rename QtyOnHand tomorrow; only this mapping changes, downstream contexts do not notice.
/// </summary>
public sealed class InventoryOpenHostService : IStockAvailability
{
    private readonly Dictionary<string, StockItem> _items = new(StringComparer.OrdinalIgnoreCase);

    public void Add(StockItem item) => _items[item.Sku] = item;

    public StockAvailabilityV1? GetAvailability(string sku) =>
        _items.TryGetValue(sku, out var item)
            ? new StockAvailabilityV1(item.Sku, Math.Max(0, item.QtyOnHand - item.QtyReserved))
            : null;
}
