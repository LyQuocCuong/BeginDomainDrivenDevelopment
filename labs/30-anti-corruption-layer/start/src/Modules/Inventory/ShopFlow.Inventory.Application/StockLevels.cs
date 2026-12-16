using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Contracts;

namespace ShopFlow.Inventory.Application;

public sealed record GetStockLevelsQuery(IReadOnlyCollection<string> Skus) : IQuery<IReadOnlyList<StockLevel>>;

public sealed class GetStockLevelsHandler(IStockReadModel stock) : IQueryHandler<GetStockLevelsQuery, IReadOnlyList<StockLevel>>
{
    public Task<IReadOnlyList<StockLevel>> HandleAsync(GetStockLevelsQuery query, CancellationToken ct = default) =>
        stock.GetLevelsAsync(query.Skus, ct);
}

/// <summary>
/// Lab 27: the FACADE of the module — the implementation of its public contract. Other modules call IInventoryModule;
/// this class turns their calls into the module's own queries. It is internal: nobody outside can depend on it.
/// </summary>
internal sealed class InventoryModule(IDispatcher dispatcher) : IInventoryModule
{
    public async Task<IReadOnlyList<StockShortage>> FindShortagesAsync(IReadOnlyCollection<RequestedItem> items, CancellationToken ct = default)
    {
        var wanted = items.GroupBy(i => i.Sku.Trim().ToUpperInvariant())
            .Select(g => (Sku: g.Key, Quantity: g.Sum(i => i.Quantity)))
            .ToList();
        var levels = (await dispatcher.QueryAsync(new GetStockLevelsQuery(wanted.Select(w => w.Sku).ToList()), ct))
            .ToDictionary(l => l.Sku, StringComparer.OrdinalIgnoreCase);

        // A SKU Inventory does not track is NOT available: ShopFlow never sells what is not in a warehouse.
        return wanted
            .Select(w => (w.Sku, w.Quantity, Available: levels.TryGetValue(w.Sku, out var level) ? level.Available : 0))
            .Where(w => w.Quantity > w.Available)
            .Select(w => new StockShortage(w.Sku, w.Quantity, w.Available))
            .ToList();
    }

    public async Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct = default) =>
        (await dispatcher.QueryAsync(new GetStockLevelsQuery([sku.Trim().ToUpperInvariant()]), ct)).SingleOrDefault();
}
