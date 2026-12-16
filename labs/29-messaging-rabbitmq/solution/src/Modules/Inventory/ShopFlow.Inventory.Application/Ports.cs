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

/// <summary>
/// Lab 28: the module's INBOX — remembers which integration events each handler has already handled, so an event
/// delivered twice (the outbox guarantees AT-LEAST-once, not exactly-once) is handled once. The record is saved by
/// <see cref="IInventoryUnitOfWork"/> together with the handler's changes: if the handler fails, it is not recorded.
/// </summary>
public interface IInventoryInbox
{
    /// <returns>False if <paramref name="handler"/> already handled <paramref name="eventId"/>: do nothing then.</returns>
    Task<bool> TryStartAsync(Guid eventId, string handler, CancellationToken ct = default);
}

/// <summary>Read side of the module (Lab 17): stock levels as DTOs, without loading aggregates.</summary>
public interface IStockReadModel
{
    Task<IReadOnlyList<StockLevel>> GetLevelsAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default);
}
