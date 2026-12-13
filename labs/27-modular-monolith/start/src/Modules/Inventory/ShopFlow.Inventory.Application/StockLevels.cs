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
        // TODO Lab 27: answer Ordering's question through the module's OWN query (dispatcher → GetStockLevelsQuery):
        //   • add up the quantities of the same SKU (case-insensitive),
        //   • a SKU Inventory does not track counts as 0 available,
        //   • return only the SKUs whose requested quantity is above the available one.
        await Task.CompletedTask;
        return [];
    }

    public async Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct = default) =>
        (await dispatcher.QueryAsync(new GetStockLevelsQuery([sku.Trim().ToUpperInvariant()]), ct)).SingleOrDefault();
}
