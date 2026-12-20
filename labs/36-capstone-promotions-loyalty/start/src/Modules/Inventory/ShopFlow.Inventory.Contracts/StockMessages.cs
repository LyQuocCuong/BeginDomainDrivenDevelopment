namespace ShopFlow.Inventory.Contracts;

// Lab 31 — Inventory's MESSAGE contract, next to its query contract (IInventoryModule). Until Lab 30 Inventory listened
// to Ordering's events (choreography: it decided by itself to reserve on OrderPlaced). Now the order's fulfilment is
// ORCHESTRATED by a process manager in Ordering, which sends Inventory COMMANDS and waits for its REPLIES. Inventory owns
// these types: Ordering depends on Inventory's contract, Inventory no longer knows Ordering at all.
// Same rules as every contract (Lab 27/29): primitives only, past tense for replies, additive changes only.

/// <summary>Lab 31: where Inventory's messages travel when RabbitMQ is used.</summary>
public static class InventoryTopology
{
    /// <summary>Inventory's command queue: anyone may ask, Inventory alone handles them, one at a time.</summary>
    public const string CommandsQueue = "inventory.commands";

    /// <summary>A fanout exchange for Inventory's replies; the asker binds its own queue to it.</summary>
    public const string RepliesExchange = "inventory.replies";
}

public sealed record StockLine(string Sku, int Quantity);

/// <summary>
/// Hold these units for the order until <paramref name="HoldUntil"/> — the RESERVATION PATTERN: a hold that nobody
/// confirms ends by itself, so a crashed or forgetful caller cannot lock the stock forever.
/// <paramref name="CommandId"/> makes a redelivery recognisable (Inventory's inbox).
/// </summary>
public sealed record ReserveStock(Guid CommandId, Guid OrderId, IReadOnlyList<StockLine> Items, DateTimeOffset HoldUntil);

/// <summary>The order was paid: keep its units until they are shipped (no more expiry).</summary>
public sealed record ConfirmReservation(Guid CommandId, Guid OrderId, IReadOnlyList<StockLine> Items);

/// <summary>A compensation: give the order's units back (cancelled, unpaid…). Safe for an order that holds nothing.</summary>
public sealed record ReleaseStock(Guid CommandId, Guid OrderId, IReadOnlyList<StockLine> Items, string Reason);

/// <summary>Inventory's answer to <see cref="ReserveStock"/> or <see cref="ConfirmReservation"/>.</summary>
public abstract record StockReply(Guid OrderId);

/// <summary>The units are held. Carries the lines, so a process that already ended can still give them back.</summary>
public sealed record ReservationMade(Guid OrderId, IReadOnlyList<StockLine> Items, DateTimeOffset HoldUntil) : StockReply(OrderId);

public sealed record ReservationRefused(Guid OrderId, string Reason) : StockReply(OrderId);

public sealed record ReservationConfirmed(Guid OrderId) : StockReply(OrderId);

/// <summary>The hold had expired and the units were sold meanwhile: the paid order cannot be served.</summary>
public sealed record ReservationLost(Guid OrderId, string Reason) : StockReply(OrderId);
