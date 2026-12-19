using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 32: the event store of the fast tests (no connection string) — one list of events per SKU, shared by every
/// scope. It checks versions exactly like Marten does, so the concurrency tests mean the same thing in both.
/// </summary>
public sealed class InMemoryEventStreams
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, List<RecordedStockEvent>> _streams = [];
    private readonly Dictionary<string, StockSnapshot> _snapshots = [];

    public static InMemoryEventStreams WithDemoStock(TimeProvider clock)
    {
        var streams = new InMemoryEventStreams();
        foreach (var (sku, onHand) in DemoStock.Items)
            streams.Commit([(sku, 0, [new StockReceived(sku, onHand)])], [], clock.GetUtcNow());
        return streams;
    }

    public IReadOnlyList<RecordedStockEvent> Stream(string sku)
    {
        lock (_gate) return _streams.TryGetValue(sku, out var stream) ? stream.ToList() : [];
    }

    public StockSnapshot? Snapshot(string sku)
    {
        lock (_gate) return _snapshots.GetValueOrDefault(sku);
    }

    /// <summary>For tests and tools — what a snapshot job does: replace the cached state of a stream.</summary>
    public void SaveSnapshot(StockSnapshot snapshot)
    {
        lock (_gate) _snapshots[snapshot.Sku] = snapshot;
    }

    internal void Commit(
        IReadOnlyList<(string Sku, long ExpectedVersion, IReadOnlyList<IDomainEvent> Events)> appends,
        IReadOnlyList<StockSnapshot> snapshots, DateTimeOffset now)
    {
        lock (_gate)
        {
            // Check EVERY stream first: all of them are written, or none (one transaction).
            foreach (var (sku, expected, _) in appends)
            {
                var actual = _streams.TryGetValue(sku, out var stream) ? stream.Count : 0;
                if (actual != expected)
                    throw new ConcurrencyConflictException(
                        $"Stream '{sku}' is at version {actual}, the change expected {expected}: someone else changed it first.");
            }

            foreach (var (sku, _, events) in appends)
            {
                var stream = _streams.TryGetValue(sku, out var existing) ? existing : _streams[sku] = [];
                foreach (var domainEvent in events)
                    stream.Add(new RecordedStockEvent(stream.Count + 1, now, domainEvent));
            }
            foreach (var snapshot in snapshots)
                _snapshots[snapshot.Sku] = snapshot;
        }
    }
}

/// <summary>Per scope: queues the appends until the unit of work commits, like a Marten session.</summary>
internal sealed class InMemoryStockEventStore(InMemoryEventStreams streams, InMemoryInventoryInbox inbox, TimeProvider clock)
    : IStockEventStore
{
    private readonly List<(string Sku, long ExpectedVersion, IReadOnlyList<IDomainEvent> Events)> _appends = [];
    private readonly List<StockSnapshot> _snapshots = [];

    public Task<IReadOnlyList<RecordedStockEvent>> ReadAsync(string sku, long afterVersion, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RecordedStockEvent>>(streams.Stream(sku).Where(e => e.Version > afterVersion).ToList());

    public Task<StockSnapshot?> FindSnapshotAsync(string sku, CancellationToken ct = default) =>
        Task.FromResult(streams.Snapshot(sku));

    public void Append(string sku, long expectedVersion, IReadOnlyList<IDomainEvent> events) =>
        _appends.Add((sku, expectedVersion, events));

    public void Store(StockSnapshot snapshot) => _snapshots.Add(snapshot);

    public Task CommitAsync(CancellationToken ct = default)
    {
        streams.Commit(_appends, _snapshots, clock.GetUtcNow());
        _appends.Clear();
        _snapshots.Clear();
        inbox.Commit();
        return Task.CompletedTask;
    }
}
