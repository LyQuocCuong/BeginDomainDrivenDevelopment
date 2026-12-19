using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Domain;

/// <summary>
/// Stock held back for one order: which order, how many units. A value object inside the StockItem.
/// Lab 31 (Reservation pattern): <paramref name="HoldUntil"/> — a hold that is not confirmed in time EXPIRES; null = held
/// until shipped (confirmed after payment).
/// </summary>
public sealed record Reservation(Guid OrderId, int Quantity, DateTimeOffset? HoldUntil = null)
{
    public bool HasExpired(DateTimeOffset now) => HoldUntil is { } until && until <= now;
}

/// <summary>
/// Lab 32 — the state of a StockItem at <paramref name="Version"/>, saved now and then so that loading does not replay
/// the whole stream: load the snapshot, then only the events after it. A snapshot is a CACHE of the fold — it can be
/// deleted at any time and rebuilt from the events, never the other way round. <paramref name="Shape"/> changes when
/// Apply changes: an old snapshot then no longer describes what the events mean, and it is ignored.
/// </summary>
public sealed record StockSnapshot(
    string Sku, long Version, int OnHand, IReadOnlyList<Reservation> Reservations, int Shape = StockSnapshot.CurrentShape)
{
    public const int CurrentShape = 1;

    public bool IsCurrent => Shape == CurrentShape;
}

/// <summary>
/// Lab 27 — the aggregate of the Inventory module: the stock of ONE SKU in the warehouse.
/// Invariant (checked when RESERVING): an order is never promised more than Available. Each reservation remembers its
/// order, so duplicate or late commands change nothing.
/// Lab 32 — EVENT-SOURCED: nothing but its events is stored (one stream per SKU, the stream key is the SKU). The
/// numbers are the fold of the stream, and the stream answers "why is the stock of this SKU 7?" — every receipt,
/// reservation, release and adjustment, in order.
/// </summary>
public sealed class StockItem : EventSourcedAggregate
{
    private readonly List<Reservation> _reservations = [];

    private StockItem(Sku sku) => Sku = sku;

    /// <summary>The identity of the aggregate — and of its stream in the event store.</summary>
    public Sku Sku { get; }

    public int OnHand { get; private set; }

    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

    public int Reserved => _reservations.Sum(r => r.Quantity);

    /// <summary>
    /// Never below 0. A stocktake may find FEWER units than are reserved (they were stolen, broken…): the books must
    /// then say so — the event is a fact — and nothing more can be reserved until stock arrives.
    /// </summary>
    public int Available => Math.Max(0, OnHand - Reserved);

    /// <summary>A SKU seen for the first time: an empty item, whose first event will start its stream.</summary>
    public static StockItem Track(Sku sku) => new(sku);

    /// <summary>Rebuilds the item from its stream: the state is the fold of the events.</summary>
    public static StockItem FromHistory(Sku sku, IEnumerable<IDomainEvent> history)
    {
        var item = new StockItem(sku);
        item.LoadFromHistory(history);
        return item;
    }

    /// <summary>Restores the state a snapshot remembers; the events after <see cref="StockSnapshot.Version"/> follow.</summary>
    public static StockItem FromSnapshot(StockSnapshot snapshot)
    {
        var item = new StockItem(new Sku(snapshot.Sku)) { OnHand = snapshot.OnHand };
        item._reservations.AddRange(snapshot.Reservations);
        item.RestoreVersion(snapshot.Version);
        return item;
    }

    public StockSnapshot ToSnapshot() => new(Sku.Value, Version, OnHand, _reservations.ToList());

    // ── Decisions: check the rules, then raise the fact ─────────────────────────────────────────────────────────────

    /// <summary>Goods arrived at the warehouse.</summary>
    public void Receive(Quantity quantity) => Raise(new StockReceived(Sku.Value, quantity.Value));

    public bool HasReservationFor(Guid orderId) => _reservations.Any(r => r.OrderId == orderId);

    /// <summary>Asks without changing anything — lets a handler check EVERY line before holding any (all or nothing).</summary>
    public Result CanReserve(Guid orderId, Quantity quantity) =>
        HasReservationFor(orderId) || quantity.Value <= Available
            ? Result.Success()
            : InventoryErrors.InsufficientStock(Sku, quantity.Value, Available);

    public Result Reserve(Guid orderId, Quantity quantity, DateTimeOffset? holdUntil = null)
    {
        if (HasReservationFor(orderId)) return Result.Success();   // the same order twice: nothing more to hold
        var allowed = CanReserve(orderId, quantity);
        if (allowed.IsFailure) return allowed;

        Raise(new StockReserved(Sku.Value, orderId, quantity.Value, holdUntil));
        return Result.Success();
    }

    /// <summary>
    /// Lab 31: the order was paid — keep its units until shipped. Its hold may have EXPIRED meanwhile: then the units are
    /// held again if they are still there, otherwise the reservation is lost (someone else bought them).
    /// </summary>
    public Result Confirm(Guid orderId, Quantity quantity)
    {
        var held = _reservations.FirstOrDefault(r => r.OrderId == orderId);
        if (held is { HoldUntil: null }) return Result.Success();    // already confirmed (a redelivery)
        if (held is not null)
        {
            Raise(new StockReservationConfirmed(Sku.Value, orderId, held.Quantity));
            return Result.Success();
        }

        var allowed = CanReserve(orderId, quantity);
        if (allowed.IsFailure) return allowed;
        Raise(new StockReserved(Sku.Value, orderId, quantity.Value, HoldUntil: null));
        return Result.Success();
    }

    /// <summary>
    /// Lab 31: ends every hold whose time is up. The domain reads no clock — the time is passed in, and Inventory calls
    /// this before it decides anything (lazy expiry: no background job needed for correctness).
    /// </summary>
    public void ReleaseExpired(DateTimeOffset now)
    {
        foreach (var expired in _reservations.Where(r => r.HasExpired(now)).ToList())
            Raise(new ReservationReleased(Sku.Value, expired.OrderId, expired.Quantity, ReleaseReasons.Expired));
    }

    /// <summary>Gives back what <paramref name="orderId"/> held; nothing when it held nothing (already released, never reserved).</summary>
    public void Release(Guid orderId, string reason = ReleaseReasons.Released)
    {
        var held = _reservations.Where(r => r.OrderId == orderId).Sum(r => r.Quantity);
        if (held > 0)
            Raise(new ReservationReleased(Sku.Value, orderId, held, reason));
    }

    /// <summary>
    /// Lab 32: the books are corrected by a NEW event — a stocktake found 3 units fewer, or a receipt was keyed as 10
    /// instead of 1. The wrong receipt stays in the stream: the history shows the mistake AND its correction, which is
    /// exactly what an accountant (or an auditor) wants to see.
    /// </summary>
    public Result Adjust(int delta, AdjustmentReason reason)
    {
        if (delta == 0)
            return InventoryErrors.NothingToAdjust(Sku);
        if (OnHand + delta < 0)
            return InventoryErrors.AdjustmentBelowZero(Sku, delta, OnHand);

        // TODO Lab 32 (1): the books are corrected by a NEW event. Raise a StockAdjusted(Sku.Value, delta, reason) —
        //   do NOT touch OnHand here: Raise applies the event, and a state change without an event is lost at the
        //   next load (the stream is all there is). Then handle StockAdjusted in Apply below.
        return Result.Success();
    }

    // ── Apply: facts only — no rule is checked here, ever ───────────────────────────────────────────────────────────

    protected override void Apply(IDomainEvent domainEvent)
    {
        switch (domainEvent)
        {
            case StockReceived received:
                // NOT new Quantity(received.Quantity): today's rules (at most 999 a time) must not reject yesterday's facts.
                OnHand += received.Quantity;
                break;
            case StockReserved reserved:
                _reservations.Add(new Reservation(reserved.OrderId, reserved.Quantity, reserved.HoldUntil));
                break;
            case StockReservationConfirmed confirmed:
                var held = _reservations.FindIndex(r => r.OrderId == confirmed.OrderId);
                if (held >= 0) _reservations[held] = _reservations[held] with { HoldUntil = null };
                break;
            case ReservationReleased released:
                _reservations.RemoveAll(r => r.OrderId == released.OrderId);
                break;
            case StockAdjusted:
                // TODO Lab 32 (1): apply the fact — OnHand changes by its Delta. No rule here (it may go below Reserved).
                break;
            default:
                throw new InvalidOperationException($"A StockItem does not know the event {domainEvent.GetType().Name}.");
        }
    }
}

public static class ReleaseReasons
{
    public const string Released = "released";
    public const string Expired = "hold expired";
}

public static class InventoryErrors
{
    public static Error InsufficientStock(Sku sku, int requested, int available) =>
        new("inventory.insufficient_stock", $"Only {available} unit(s) of {sku} available, {requested} requested.");

    public static Error UnknownSku(string sku) =>
        Error.NotFound("inventory.unknown_sku", $"Inventory does not track SKU '{sku}'.");

    public static Error NothingToAdjust(Sku sku) =>
        new("inventory.nothing_to_adjust", $"An adjustment of {sku} must add or remove at least one unit.");

    public static Error AdjustmentBelowZero(Sku sku, int delta, int onHand) =>
        new("inventory.adjustment_below_zero", $"{sku} has {onHand} unit(s) on hand: it cannot lose {-delta}.");
}

/// <summary>
/// Port of the Inventory module. Like every repository since Lab 16: no Save — the unit of work commits.
/// Lab 32: the same port for an event-sourced aggregate. Behind it, "find" means "replay the stream" and the unit of
/// work APPENDS the new events — the handlers do not know, and do not need to.
/// </summary>
public interface IStockItemRepository
{
    Task<StockItem?> FindAsync(Sku sku, CancellationToken ct = default);

    Task<IReadOnlyList<StockItem>> FindManyAsync(IReadOnlyCollection<Sku> skus, CancellationToken ct = default);

    Task AddAsync(StockItem item, CancellationToken ct = default);
}
