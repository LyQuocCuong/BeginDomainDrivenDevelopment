using ShopFlow.Inventory.Contracts;

namespace ShopFlow.TestKit;

/// <summary>
/// Lab 27: a test double of ANOTHER module's public contract. Ordering's unit tests do not need the Inventory module —
/// only its promise (IInventoryModule). By default everything is in stock; <see cref="Stock"/> limits a SKU.
/// </summary>
public sealed class FakeInventoryModule : IInventoryModule
{
    private readonly Dictionary<string, int> _available = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Only <paramref name="available"/> units of <paramref name="sku"/> can be served.</summary>
    public FakeInventoryModule Stock(string sku, int available)
    {
        _available[sku] = available;
        return this;
    }

    public List<IReadOnlyCollection<RequestedItem>> Asked { get; } = [];

    public Task<IReadOnlyList<StockShortage>> FindShortagesAsync(IReadOnlyCollection<RequestedItem> items, CancellationToken ct = default)
    {
        Asked.Add(items);
        return Task.FromResult<IReadOnlyList<StockShortage>>(items
            .Where(i => _available.TryGetValue(i.Sku, out var available) && i.Quantity > available)
            .Select(i => new StockShortage(i.Sku, i.Quantity, _available[i.Sku]))
            .ToList());
    }

    public Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct = default) =>
        Task.FromResult(_available.TryGetValue(sku, out var available) ? new StockLevel(sku, available, 0, available) : null);
}
