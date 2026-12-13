using ShopFlow.Inventory.Contracts;

namespace ShopFlow.Inventory.Application;

/// <summary>
/// Lab 27: the Inventory module's OWN unit of work (its own DbContext, its own transaction). Deliberately not the
/// Ordering one: a module never commits another module's changes.
/// </summary>
public interface IInventoryUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Read side of the module (Lab 17): stock levels as DTOs, without loading aggregates.</summary>
public interface IStockReadModel
{
    Task<IReadOnlyList<StockLevel>> GetLevelsAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default);
}
