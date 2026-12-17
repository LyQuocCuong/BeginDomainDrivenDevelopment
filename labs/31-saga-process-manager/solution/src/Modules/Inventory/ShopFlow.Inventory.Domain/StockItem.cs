using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Domain;

public readonly record struct StockItemId(Guid Value)
{
    public static StockItemId New() => new(Guid.CreateVersion7());
}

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
/// Lab 27 — the aggregate of the Inventory module: the stock of ONE SKU in the warehouse.
/// Invariant: Reserved never exceeds OnHand (no overselling). Each reservation remembers its order, so a reservation is
/// made at most once per order and a cancellation releases exactly what that order held — duplicate or late events
/// change nothing (a first taste of idempotency; Lab 28 makes every consumer idempotent).
/// </summary>
public sealed class StockItem : AggregateRoot<StockItemId>
{
    private readonly List<Reservation> _reservations = [];

    private StockItem(StockItemId id, Sku sku) : base(id) => Sku = sku;

    /// <summary>For EF Core only.</summary>
    private StockItem() : base(StockItemId.New()) => Sku = null!;

    public Sku Sku { get; private set; }

    public int OnHand { get; private set; }

    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

    public int Reserved => _reservations.Sum(r => r.Quantity);

    public int Available => OnHand - Reserved;

    public static StockItem Track(Sku sku) => new(StockItemId.New(), sku);

    /// <summary>Goods arrived at the warehouse.</summary>
    public void Receive(Quantity quantity)
    {
        OnHand += quantity.Value;
        Raise(new StockReceived(Id, Sku, quantity.Value, OnHand));
    }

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

        _reservations.Add(new Reservation(orderId, quantity.Value, holdUntil));
        Raise(new StockReserved(Id, Sku, orderId, quantity.Value));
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
            _reservations[_reservations.IndexOf(held)] = held with { HoldUntil = null };
            Raise(new StockReservationConfirmed(Id, Sku, orderId, held.Quantity));
            return Result.Success();
        }

        var allowed = CanReserve(orderId, quantity);
        if (allowed.IsFailure) return allowed;
        _reservations.Add(new Reservation(orderId, quantity.Value));
        Raise(new StockReserved(Id, Sku, orderId, quantity.Value));
        return Result.Success();
    }

    /// <summary>
    /// Lab 31: ends every hold whose time is up. The domain reads no clock — the time is passed in, and Inventory calls
    /// this before it decides anything (lazy expiry: no background job needed for correctness).
    /// </summary>
    public void ReleaseExpired(DateTimeOffset now)
    {
        foreach (var expired in _reservations.Where(r => r.HasExpired(now)).ToList())
        {
            _reservations.Remove(expired);
            Raise(new StockReleased(Id, Sku, expired.OrderId, expired.Quantity));
        }
    }

    /// <summary>Gives back what <paramref name="orderId"/> held; nothing when it held nothing (already released, never reserved).</summary>
    public void Release(Guid orderId)
    {
        var held = _reservations.Where(r => r.OrderId == orderId).ToList();
        if (held.Count == 0) return;

        _reservations.RemoveAll(r => r.OrderId == orderId);
        Raise(new StockReleased(Id, Sku, orderId, held.Sum(r => r.Quantity)));
    }
}

public sealed record StockReceived(StockItemId StockItemId, Sku Sku, int Quantity, int OnHand) : IDomainEvent;

public sealed record StockReserved(StockItemId StockItemId, Sku Sku, Guid OrderId, int Quantity) : IDomainEvent;

public sealed record StockReleased(StockItemId StockItemId, Sku Sku, Guid OrderId, int Quantity) : IDomainEvent;

public sealed record StockReservationConfirmed(StockItemId StockItemId, Sku Sku, Guid OrderId, int Quantity) : IDomainEvent;

public static class InventoryErrors
{
    public static Error InsufficientStock(Sku sku, int requested, int available) =>
        new("inventory.insufficient_stock", $"Only {available} unit(s) of {sku} available, {requested} requested.");

    public static Error UnknownSku(string sku) =>
        Error.NotFound("inventory.unknown_sku", $"Inventory does not track SKU '{sku}'.");
}

/// <summary>Port of the Inventory module. Like every repository since Lab 16: no Save — the unit of work commits.</summary>
public interface IStockItemRepository
{
    Task<StockItem?> FindAsync(Sku sku, CancellationToken ct = default);

    Task<IReadOnlyList<StockItem>> FindManyAsync(IReadOnlyCollection<Sku> skus, CancellationToken ct = default);

    Task AddAsync(StockItem item, CancellationToken ct = default);
}
