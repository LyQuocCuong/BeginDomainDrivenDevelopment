namespace ShopFlow.Inventory.Contracts;

/// <summary>
/// Lab 27: the ONLY way another module may ask Inventory something synchronously. It hides everything behind it:
/// the StockItem aggregate, the inventory schema, the tables and their columns can all change without breaking the
/// callers, as long as this interface keeps its promise. Only primitives cross the boundary.
/// </summary>
public interface IInventoryModule
{
    /// <summary>The items that cannot be served right now (an empty list = everything is available).</summary>
    Task<IReadOnlyList<StockShortage>> FindShortagesAsync(IReadOnlyCollection<RequestedItem> items, CancellationToken ct = default);

    /// <summary>Stock of one SKU, or null when Inventory does not track it.</summary>
    Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct = default);
}

public sealed record RequestedItem(string Sku, int Quantity);

public sealed record StockShortage(string Sku, int Requested, int Available);

public sealed record StockLevel(string Sku, int OnHand, int Reserved, int Available);
