using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 32 — all an event store has to do for an aggregate, for one unit of work. Two adapters: Marten on PostgreSQL
/// (<see cref="MartenStockEventStore"/>) and an in-memory one for the fast tests (<see cref="InMemoryStockEventStore"/>).
/// </summary>
internal interface IStockEventStore
{
    /// <summary>The events of the stream AFTER <paramref name="afterVersion"/>, oldest first (0 = the whole stream).</summary>
    Task<IReadOnlyList<RecordedStockEvent>> ReadAsync(string sku, long afterVersion, CancellationToken ct = default);

    Task<StockSnapshot?> FindSnapshotAsync(string sku, CancellationToken ct = default);

    /// <summary>
    /// Queues <paramref name="events"/> for the stream. On commit the store checks that the stream is STILL at
    /// <paramref name="expectedVersion"/> (0 = it must not exist yet): someone else appended meanwhile → nothing is
    /// written, <see cref="ConcurrencyConflictException"/>.
    /// </summary>
    void Append(string sku, long expectedVersion, IReadOnlyList<IDomainEvent> events);

    void Store(StockSnapshot snapshot);

    /// <summary>One transaction: every queued stream, snapshot and inbox record — or none.</summary>
    Task CommitAsync(CancellationToken ct = default);
}

/// <summary>
/// When to save a snapshot: each time a stream crosses a multiple of <paramref name="Every"/> events. Most stock
/// streams are short and a snapshot is pure overhead; a best-seller with thousands of events loads from its snapshot
/// plus the few events after it. Measure before you snapshot (see the README).
/// </summary>
public sealed record SnapshotPolicy(int Every)
{
    public static readonly SnapshotPolicy Default = new(50);

    public bool ShouldSnapshot(long fromVersion, long toVersion) => toVersion / Every > fromVersion / Every;
}

/// <summary>
/// Lab 32: the repository of an event-sourced aggregate. Load = snapshot (if any) + the events after it, folded.
/// It remembers what it loaded (an identity map per scope) so that the unit of work can append the new events.
/// </summary>
public sealed class EventSourcedStockItemRepository : IStockItemRepository
{
    private readonly IStockEventStore _store;
    private readonly Dictionary<Sku, StockItem> _loaded = [];

    internal EventSourcedStockItemRepository(IStockEventStore store) => _store = store;

    internal IReadOnlyCollection<StockItem> Loaded => _loaded.Values;

    public async Task<StockItem?> FindAsync(Sku sku, CancellationToken ct = default)
    {
        if (_loaded.TryGetValue(sku, out var known)) return known;

        // TODO Lab 32 (2): start from the SNAPSHOT when there is one — _store.FindSnapshotAsync(sku.Value, ct) — but only
        //   if it IsCurrent (an older Shape no longer means what the events mean). Then only the events after its
        //   Version are read and folded on top of StockItem.FromSnapshot(snapshot).
        StockSnapshot? snapshot = null;
        var events = await _store.ReadAsync(sku.Value, snapshot?.Version ?? 0, ct);
        if (snapshot is null && events.Count == 0) return null;   // no stream: Inventory does not track this SKU

        var item = snapshot is null ? StockItem.Track(sku) : StockItem.FromSnapshot(snapshot);
        item.LoadFromHistory(events.Select(e => e.Event));
        return _loaded[sku] = item;
    }

    public async Task<IReadOnlyList<StockItem>> FindManyAsync(IReadOnlyCollection<Sku> skus, CancellationToken ct = default)
    {
        var found = new List<StockItem>();
        foreach (var sku in skus.Distinct())
            if (await FindAsync(sku, ct) is { } item) found.Add(item);
        return found;
    }

    public Task AddAsync(StockItem item, CancellationToken ct = default)
    {
        _loaded[item.Sku] = item;
        return Task.CompletedTask;
    }
}

/// <summary>Commit = append each loaded item's new events at its loaded version, snapshot when due, then dispatch.</summary>
internal sealed class EventSourcedInventoryUnitOfWork(
    EventSourcedStockItemRepository items, IStockEventStore store, SnapshotPolicy snapshots, IDomainEventDispatcher events)
    : IInventoryUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        var changed = items.Loaded.Where(i => i.DomainEvents.Count > 0).ToList();
        foreach (var item in changed)
        {
            store.Append(item.Sku.Value, item.PersistedVersion, item.DomainEvents.ToList());
            // TODO Lab 32 (3): when the stream crosses a multiple of the policy (snapshots.ShouldSnapshot(from, to)),
            //   store item.ToSnapshot() in the same commit.
        }

        await store.CommitAsync(ct);   // throws ConcurrencyConflictException if a stream moved since it was loaded

        await events.DispatchAsync(changed.SelectMany(i => i.PullDomainEvents()).ToList(), ct);
    }
}

/// <summary>Lab 32: the stock levels ARE the fold (Lab 33 replaces this with a projection kept up to date by events).</summary>
internal sealed class EventSourcedStockReadModel(EventSourcedStockItemRepository items) : IStockReadModel
{
    public async Task<IReadOnlyList<StockLevel>> GetLevelsAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default) =>
        (await items.FindManyAsync(skus.Where(Sku.IsValid).Select(s => new Sku(s)).ToList(), ct))
            .Select(i => new StockLevel(i.Sku.Value, i.OnHand, i.Reserved, i.Available))
            .ToList();
}

internal sealed class StockEventLog(IStockEventStore store) : IStockEventLog
{
    public Task<IReadOnlyList<RecordedStockEvent>> ReadStreamAsync(Sku sku, CancellationToken ct = default) =>
        store.ReadAsync(sku.Value, 0, ct);
}

/// <summary>Demo stock, written as the first event of each stream. IP16-PRO-1TB is the flash-sale item: only 2.</summary>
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
