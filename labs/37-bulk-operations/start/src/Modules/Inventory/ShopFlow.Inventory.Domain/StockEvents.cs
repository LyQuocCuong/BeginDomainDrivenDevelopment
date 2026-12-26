using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Inventory.Domain;

// Lab 32 — the events ARE the data of the Inventory module: stored for ever, read back by code that does not exist
// yet. So they are plain, flat, past-tense FACTS, with primitive fields (a string SKU, not the Sku value object): what
// is written today must still be readable after the classes around it have changed. Changing one later = a new version
// plus an UPCASTER (see StockAdjusted and InventoryEventStore), never an edit of what was stored.

/// <summary>Goods arrived at the warehouse.</summary>
public sealed record StockReceived(string Sku, int Quantity) : IDomainEvent;

/// <summary>Units held back for an order, until <paramref name="HoldUntil"/> (null: until shipped).</summary>
public sealed record StockReserved(string Sku, Guid OrderId, int Quantity, DateTimeOffset? HoldUntil) : IDomainEvent;

/// <summary>The order was paid: its hold no longer expires.</summary>
public sealed record StockReservationConfirmed(string Sku, Guid OrderId, int Quantity) : IDomainEvent;

/// <summary>An order's units are available again — cancelled, compensated or expired (<paramref name="Reason"/>).</summary>
public sealed record ReservationReleased(string Sku, Guid OrderId, int Quantity, string Reason) : IDomainEvent;

/// <summary>
/// The counted stock differs from the books: <paramref name="Delta"/> units more (positive) or fewer (negative).
/// Version 2 of this event. Version 1 ("stock_adjusted") had a single "quantity" field and no reason; the store UPCASTS
/// every v1 event it reads into this shape. A correction of a wrong receipt is ALSO an adjustment: the receipt stays.
/// </summary>
public sealed record StockAdjusted(string Sku, int Delta, AdjustmentReason Reason) : IDomainEvent;

public enum AdjustmentReason
{
    /// <summary>Recorded before reasons existed (an upcast v1 event).</summary>
    Unspecified,
    Stocktake,
    Damaged,
    Lost,
    Found,
    ReceiptCorrection,
}
