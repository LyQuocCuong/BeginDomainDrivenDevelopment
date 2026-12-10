using ShopFlow.Inventory.Domain;

namespace ShopFlow.Inventory;

// TODO Lab 04: this API hands out Inventory's internal model to everyone (Ordering included).
// Publish a stable contract instead: an Open Host Service speaking a Published Language
// (project ShopFlow.Inventory.Contracts with StockAvailabilityV1 + IStockAvailability).
public sealed class InventoryApi
{
    private readonly Dictionary<string, StockItem> _items = new(StringComparer.OrdinalIgnoreCase);

    public void Add(StockItem item) => _items[item.Sku] = item;

    public StockItem? GetStockItem(string sku) => _items.GetValueOrDefault(sku);
}
