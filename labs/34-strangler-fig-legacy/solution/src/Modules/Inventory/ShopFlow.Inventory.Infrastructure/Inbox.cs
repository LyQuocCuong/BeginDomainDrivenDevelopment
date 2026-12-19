using System.Collections.Concurrent;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Application;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>Lab 28: the handled events of the fast tests (singleton), shared by every scope.</summary>
public sealed class InMemoryInbox
{
    private readonly ConcurrentDictionary<(Guid EventId, string Handler), DateTimeOffset> _handled = new();

    public int Count => _handled.Count;

    internal bool Contains(Guid eventId, string handler) => _handled.ContainsKey((eventId, handler));

    internal void Record(Guid eventId, string handler, DateTimeOffset at) => _handled.TryAdd((eventId, handler), at);
}

/// <summary>
/// Lab 28: per scope, like the EF version — a started event is only recorded when the unit of work commits
/// (<see cref="InMemoryStockEventStore.CommitAsync"/>). A handler that throws before that leaves no trace, so it is retried.
/// </summary>
internal sealed class InMemoryInventoryInbox(InMemoryInbox inbox, TimeProvider clock) : IInventoryInbox
{
    private readonly List<(Guid EventId, string Handler)> _started = [];

    public Task<bool> TryStartAsync(Guid eventId, string handler, CancellationToken ct = default)
    {
        if (inbox.Contains(eventId, handler) || _started.Contains((eventId, handler)))
            return Task.FromResult(false);

        _started.Add((eventId, handler));
        return Task.FromResult(true);
    }

    internal void Commit()
    {
        foreach (var (eventId, handler) in _started)
            inbox.Record(eventId, handler, clock.GetUtcNow());
        _started.Clear();
    }
}
