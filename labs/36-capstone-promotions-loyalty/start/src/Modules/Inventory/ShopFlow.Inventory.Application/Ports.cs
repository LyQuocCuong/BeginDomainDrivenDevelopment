using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Contracts;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

/// <summary>
/// Lab 27: the Inventory module's OWN unit of work (its own store, its own transaction). Deliberately not the
/// Ordering one: a module never commits another module's changes.
/// Lab 32: committing = APPENDING the new events of every loaded StockItem to its stream, each checked against the
/// version it was loaded at (optimistic concurrency) — plus the inbox record, in the same transaction.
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

/// <summary>
/// Lab 32: the stream of one SKU, oldest event first — what the stock history reads (and, in Lab 33, the projections).
/// </summary>
public interface IStockEventLog
{
    Task<IReadOnlyList<RecordedStockEvent>> ReadStreamAsync(Sku sku, CancellationToken ct = default);
}

/// <summary>
/// An event as the store keeps it: its place in the stream and when it was recorded.
/// Lab 33: <paramref name="Position"/> — its place in the WHOLE store (all streams), what projections count.
/// </summary>
public sealed record RecordedStockEvent(long Version, DateTimeOffset RecordedAt, IDomainEvent Event, long Position)
{
    public ProjectedEvent ToProjected() => new(Position, Version, RecordedAt, Event);
}
