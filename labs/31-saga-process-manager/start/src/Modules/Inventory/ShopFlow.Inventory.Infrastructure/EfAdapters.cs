using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Infrastructure;

internal sealed class EfStockItemRepository(InventoryDbContext db) : IStockItemRepository
{
    public Task<StockItem?> FindAsync(Sku sku, CancellationToken ct = default) =>
        db.StockItems.SingleOrDefaultAsync(i => i.Sku == sku, ct);

    public async Task<IReadOnlyList<StockItem>> FindManyAsync(IReadOnlyCollection<Sku> skus, CancellationToken ct = default) =>
        await db.StockItems.Where(i => skus.Contains(i.Sku)).ToListAsync(ct);

    public async Task AddAsync(StockItem item, CancellationToken ct = default) => await db.StockItems.AddAsync(item, ct);
}

/// <summary>Read side: no tracking; the reserved quantity is summed in memory from the small jsonb array.</summary>
internal sealed class EfStockReadModel(InventoryDbContext db) : IStockReadModel
{
    public async Task<IReadOnlyList<StockLevel>> GetLevelsAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default)
    {
        var wanted = skus.Where(Sku.IsValid).Select(s => new Sku(s)).ToList();
        var items = await db.StockItems.AsNoTracking().Where(i => wanted.Contains(i.Sku)).ToListAsync(ct);
        return items.Select(i => new StockLevel(i.Sku.Value, i.OnHand, i.Reserved, i.Available)).ToList();
    }
}

internal sealed class EfInventoryUnitOfWork(InventoryDbContext db, IDomainEventDispatcher events) : IInventoryUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            throw new ConcurrencyConflictException("A stock item was changed by another request since it was loaded.", conflict);
        }

        var raised = db.ChangeTracker.Entries<IHasDomainEvents>().SelectMany(e => e.Entity.PullDomainEvents()).ToList();
        await events.DispatchAsync(raised, ct);
    }
}
