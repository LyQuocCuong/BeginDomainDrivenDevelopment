using System.Collections.Concurrent;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>In-memory adapters for the fast tests (no connection string), seeded with the same demo stock as the migration.</summary>
public sealed class InMemoryStockItemRepository : IStockItemRepository
{
    private readonly ConcurrentDictionary<Sku, StockItem> _items = new();

    public IReadOnlyCollection<StockItem> All => _items.Values.ToList();

    public static InMemoryStockItemRepository WithDemoStock()
    {
        var repository = new InMemoryStockItemRepository();
        foreach (var (sku, onHand) in DemoStock.Items)
        {
            var item = StockItem.Track(new Sku(sku));
            item.Receive(new Quantity(onHand));
            item.PullDomainEvents();   // seed data, not news
            repository._items[item.Sku] = item;
        }
        return repository;
    }

    public Task<StockItem?> FindAsync(Sku sku, CancellationToken ct = default) =>
        Task.FromResult(_items.GetValueOrDefault(sku));

    public Task<IReadOnlyList<StockItem>> FindManyAsync(IReadOnlyCollection<Sku> skus, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StockItem>>(skus.Distinct().Where(_items.ContainsKey).Select(s => _items[s]).ToList());

    public Task AddAsync(StockItem item, CancellationToken ct = default)
    {
        _items[item.Sku] = item;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryStockReadModel(InMemoryStockItemRepository items) : IStockReadModel
{
    public Task<IReadOnlyList<StockLevel>> GetLevelsAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StockLevel>>(items.All
            .Where(i => skus.Contains(i.Sku.Value, StringComparer.OrdinalIgnoreCase))
            .Select(i => new StockLevel(i.Sku.Value, i.OnHand, i.Reserved, i.Available))
            .ToList());
}

internal sealed class InMemoryInventoryUnitOfWork(
    InMemoryStockItemRepository items, InMemoryInventoryInbox inbox, IDomainEventDispatcher events) : IInventoryUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        inbox.Commit();
        return events.DispatchAsync(items.All.Cast<IHasDomainEvents>().SelectMany(i => i.PullDomainEvents()).ToList(), ct);
    }
}

/// <summary>Demo stock (also inserted by the InitialInventory migration). IP16-PRO-1TB is the flash-sale item: only 2.</summary>
public static class DemoStock
{
    public static readonly IReadOnlyList<(string Sku, int OnHand)> Items =
    [
        ("IP16-128", 50),
        ("IP16-PRO-1TB", 2),
        ("APP-PRO2", 500),
        ("CASE-01", 900),
    ];
}
