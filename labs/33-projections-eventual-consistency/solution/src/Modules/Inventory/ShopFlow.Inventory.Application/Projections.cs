using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Inventory.Application;

// Lab 33 — PROJECTIONS: read models built FROM the events, shaped for one screen or one question. The write side
// (StockItem, Lab 32) stays the only source of truth; a projection can be deleted and rebuilt from the events at any
// time. Two projections, two lifecycles:
//   • StockLevelView    — INLINE: updated in the SAME transaction as the events. Ordering asks it "is there stock?"
//                         before it promises anything, so it must never lag (strong consistency).
//   • StockActivityView — ASYNC: updated a moment later by a background daemon. The warehouse dashboard can show data
//                         a second old (eventual consistency) — and the write path does not pay for it.
// Both are PURE functions (view, event) → view, written here once and used by Marten and by the in-memory store alike.
// Both are IDEMPOTENT: a view remembers the last stream version it applied and ignores anything at or below it, so an
// event delivered twice — a daemon that crashed before saving its progress, a resumed rebuild — is counted once.

/// <summary>An event as a projection sees it: its place in the whole store, in its stream, and when it was recorded.</summary>
/// <param name="Position">Global, increasing across all streams (Marten's sequence) — what a daemon's progress counts.</param>
/// <param name="Version">The event's place in its own stream (1 = the first).</param>
public sealed record ProjectedEvent(long Position, long Version, DateTimeOffset RecordedAt, IDomainEvent Data);

/// <summary>The stock of one SKU, ready to read: no replay, no aggregate — one document per SKU.</summary>
public sealed record StockLevelView(string Id, int OnHand, int Reserved, long Version, DateTimeOffset UpdatedAt)
{
    /// <summary>Below this many available units a SKU shows as "low" on the dashboard.</summary>
    public const int LowStockBelow = 10;

    public int Available => Math.Max(0, OnHand - Reserved);

    public bool IsLow => Available < LowStockBelow;
}

/// <summary>What happened to one SKU, counted for the warehouse dashboard.</summary>
public sealed record StockActivityView(
    string Id, int Received, int WrittenOff, int Found, int ReservationsMade, int HoldsExpired, int ReservationsReleased,
    long Version, DateTimeOffset LastActivityAt);

public static class StockLevelProjection
{
    public static StockLevelView Evolve(StockLevelView? view, string sku, ProjectedEvent e)
    {
        view ??= new StockLevelView(sku, 0, 0, 0, e.RecordedAt);
        if (e.Version <= view.Version) return view;   // already applied: an event counts ONCE, however often it comes

        var next = e.Data switch
        {
            StockReceived received => view with { OnHand = view.OnHand + received.Quantity },
            StockAdjusted adjusted => view with { OnHand = view.OnHand + adjusted.Delta },
            StockReserved reserved => view with { Reserved = view.Reserved + reserved.Quantity },
            ReservationReleased released => view with { Reserved = view.Reserved - released.Quantity },
            _ => view,   // StockReservationConfirmed: the units stay reserved
        };
        // The event's time, never the clock: a rebuild next year must give exactly the same document.
        return next with { Version = e.Version, UpdatedAt = e.RecordedAt };
    }
}

public static class StockActivityProjection
{
    public static StockActivityView Evolve(StockActivityView? view, string sku, ProjectedEvent e)
    {
        view ??= new StockActivityView(sku, 0, 0, 0, 0, 0, 0, 0, e.RecordedAt);
        if (e.Version <= view.Version) return view;   // idempotent — see the note at the top of the file

        var next = e.Data switch
        {
            StockReceived received => view with { Received = view.Received + received.Quantity },
            StockAdjusted { Delta: < 0 } lost => view with { WrittenOff = view.WrittenOff - lost.Delta },
            StockAdjusted found => view with { Found = view.Found + found.Delta },
            StockReserved => view with { ReservationsMade = view.ReservationsMade + 1 },
            ReservationReleased { Reason: ReleaseReasons.Expired } => view with { HoldsExpired = view.HoldsExpired + 1 },
            ReservationReleased => view with { ReservationsReleased = view.ReservationsReleased + 1 },
            _ => view,
        };
        return next with { Version = e.Version, LastActivityAt = e.RecordedAt };
    }
}

/// <summary>Lab 33: reads the inline projection (always up to date).</summary>
public interface IStockLevelViews
{
    Task<IReadOnlyList<StockLevelView>> GetAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default);

    Task<IReadOnlyList<StockLevelView>> ListAsync(CancellationToken ct = default);
}

/// <summary>Lab 33: reads the async projection, and how far behind the events it is.</summary>
public interface IStockActivityViews
{
    Task<IReadOnlyList<StockActivityView>> ListAsync(CancellationToken ct = default);

    /// <summary>The position of the last event the daemon has projected, and of the last event written.</summary>
    Task<ProjectionProgress> ProgressAsync(CancellationToken ct = default);

    /// <summary>Throws the views away and projects every event again, from the first one.</summary>
    Task RebuildAsync(CancellationToken ct = default);
}

public sealed record ProjectionProgress(long ProjectedPosition, long LatestPosition)
{
    public long Behind => Math.Max(0, LatestPosition - ProjectedPosition);

    public bool HasReached(long position) => ProjectedPosition >= position;
}
