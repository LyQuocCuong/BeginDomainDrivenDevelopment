using JasperFx.Events;
using JasperFx.Events.Daemon;
using Marten;
using Marten.Events.Aggregation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 33: Marten's side of the projections — thin adapters around the PURE functions of the Application layer. One
/// document per SKU (the stream key is the document id). Marten decides WHEN they run:
/// <list type="bullet">
///   <item><b>Inline</b> (<see cref="StockLevelMartenProjection"/>): inside SaveChangesAsync, same transaction as the
///   events — table inventory.mt_doc_stocklevelview.</item>
///   <item><b>Async</b> (<see cref="StockActivityMartenProjection"/>): by the async daemon (a hosted service) that reads
///   the events after its progress mark in inventory.mt_event_progression — table inventory.mt_doc_stockactivityview.</item>
/// </list>
/// </summary>
public sealed class StockLevelMartenProjection : SingleStreamProjection<StockLevelView, string>
{
    public const string ProjectionName = "StockLevel";

    public StockLevelMartenProjection() => Name = ProjectionName;

    public override StockLevelView? Evolve(StockLevelView? snapshot, string id, IEvent e) =>
        StockLevelProjection.Evolve(snapshot, id, MartenEvents.Projected(e));
}

public sealed class StockActivityMartenProjection : SingleStreamProjection<StockActivityView, string>
{
    public const string ProjectionName = "StockActivity";

    public StockActivityMartenProjection() => Name = ProjectionName;

    public override StockActivityView? Evolve(StockActivityView? snapshot, string id, IEvent e) =>
        StockActivityProjection.Evolve(snapshot, id, MartenEvents.Projected(e));
}

internal static class MartenEvents
{
    public static ProjectedEvent Projected(IEvent e) => new(e.Sequence, e.Version, e.Timestamp, (IDomainEvent)e.Data);
}

internal sealed class MartenStockLevelViews(IQuerySession session) : IStockLevelViews
{
    public async Task<IReadOnlyList<StockLevelView>> GetAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default) =>
        skus.Count == 0 ? [] : await session.LoadManyAsync<StockLevelView>(ct, skus.Distinct().ToArray());

    public async Task<IReadOnlyList<StockLevelView>> ListAsync(CancellationToken ct = default) =>
        await session.Query<StockLevelView>().ToListAsync(ct);
}

internal sealed class MartenStockActivityViews(IDocumentStore store, IQuerySession session, IServiceProvider services)
    : IStockActivityViews
{
    public async Task<IReadOnlyList<StockActivityView>> ListAsync(CancellationToken ct = default) =>
        await session.Query<StockActivityView>().ToListAsync(ct);

    public async Task<ProjectionProgress> ProgressAsync(CancellationToken ct = default)
    {
        // The daemon's mark for this projection, and the last event actually written (not Marten's sequence value,
        // which a failed append may have moved past any event).
        var shards = await store.Advanced.AllProjectionProgress(token: ct);
        var projected = shards.Where(s => s.ShardName.Split(":")[0] == StockActivityMartenProjection.ProjectionName)   // "StockActivity:All"
            .Select(s => s.Sequence).DefaultIfEmpty(0).Max();
        var latest = (await session.AdvancedSql.QueryAsync<long>(
            $"SELECT coalesce(max(seq_id), 0) FROM {InventoryEventStore.Schema}.mt_events", ct)).Single();
        return new ProjectionProgress(projected, latest);
    }

    public async Task RebuildAsync(CancellationToken ct = default)
    {
        // Rebuild through the RUNNING daemon when the host has one (it pauses the projection meanwhile); otherwise
        // (a test, a console tool) through a daemon built for the occasion.
        if (services.GetService<IProjectionCoordinator>() is { } coordinator)
        {
            await coordinator.DaemonForMainDatabase().RebuildProjectionAsync(StockActivityMartenProjection.ProjectionName, ct);
            return;
        }
        using var daemon = await store.BuildProjectionDaemonAsync();
        await daemon.RebuildProjectionAsync(StockActivityMartenProjection.ProjectionName, ct);
    }
}
