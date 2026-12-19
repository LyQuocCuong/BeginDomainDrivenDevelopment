using ShopFlow.BuildingBlocks.Application;

namespace ShopFlow.Inventory.Application;

/// <summary>
/// Lab 33 — the warehouse dashboard: every SKU with its stock (inline projection: exact) and its activity (async
/// projection: maybe a moment behind). <see cref="InventoryDashboard.Progress"/> says HOW far behind, so the screen can
/// show "updating…" instead of pretending.
/// </summary>
public sealed record GetInventoryDashboardQuery(bool LowStockOnly = false) : IQuery<InventoryDashboard>;

public sealed record InventoryDashboard(ProjectionProgress Progress, IReadOnlyList<DashboardRow> Rows);

public sealed record DashboardRow(
    string Sku, int OnHand, int Reserved, int Available, bool IsLow,
    int Received, int WrittenOff, int HoldsExpired, DateTimeOffset? LastActivityAt);

public sealed class GetInventoryDashboardHandler(IStockLevelViews levels, IStockActivityViews activity)
    : IQueryHandler<GetInventoryDashboardQuery, InventoryDashboard>
{
    public async Task<InventoryDashboard> HandleAsync(GetInventoryDashboardQuery query, CancellationToken ct = default)
    {
        // Progress FIRST: whatever the activity views show below is at least this fresh.
        var progress = await activity.ProgressAsync(ct);
        var activities = (await activity.ListAsync(ct)).ToDictionary(a => a.Id);

        var rows = (await levels.ListAsync(ct))
            .Where(l => !query.LowStockOnly || l.IsLow)
            .OrderBy(l => l.Id, StringComparer.Ordinal)
            .Select(l => activities.TryGetValue(l.Id, out var a)
                ? new DashboardRow(l.Id, l.OnHand, l.Reserved, l.Available, l.IsLow, a.Received, a.WrittenOff, a.HoldsExpired, a.LastActivityAt)
                : new DashboardRow(l.Id, l.OnHand, l.Reserved, l.Available, l.IsLow, 0, 0, 0, null))   // not projected yet
            .ToList();
        return new InventoryDashboard(progress, rows);
    }
}

/// <summary>Lab 33: how far the async projection has come — what a client polls after a write (202 Accepted).</summary>
public sealed record GetProjectionProgressQuery : IQuery<ProjectionProgress>;

public sealed class GetProjectionProgressHandler(IStockActivityViews activity) : IQueryHandler<GetProjectionProgressQuery, ProjectionProgress>
{
    public Task<ProjectionProgress> HandleAsync(GetProjectionProgressQuery query, CancellationToken ct = default) =>
        activity.ProgressAsync(ct);
}

/// <summary>Lab 33: throw the dashboard's views away and project every event again (after a bug fix in a projection).</summary>
public sealed record RebuildStockActivityCommand : ICommand<ProjectionProgress>;

public sealed class RebuildStockActivityHandler(IStockActivityViews activity) : ICommandHandler<RebuildStockActivityCommand, ProjectionProgress>
{
    public async Task<ProjectionProgress> HandleAsync(RebuildStockActivityCommand command, CancellationToken ct = default)
    {
        await activity.RebuildAsync(ct);
        return await activity.ProgressAsync(ct);
    }
}
