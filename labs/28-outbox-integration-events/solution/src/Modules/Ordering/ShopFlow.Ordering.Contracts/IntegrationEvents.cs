namespace ShopFlow.Ordering.Contracts;

// Lab 27: INTEGRATION events — the facts the Ordering module PUBLISHES for other modules. Unlike domain events
// (OrderPlaced, OrderCancelled in Ordering.Domain) they are a public contract:
//   • only primitives (Guid, string, int) — no Ordering value object leaks out (OrderId, Sku, Money…),
//   • immutable, past tense, self-contained (subscribers must not call back to ask "which lines?"),
//   • changed only in a backward-compatible way (add a field, never rename or remove one — Lab 28 versions them).

/// <summary>One line of an order as other modules need it: which SKU, how many.</summary>
public sealed record OrderedItem(string Sku, int Quantity);

/// <summary>An order was placed and committed. Inventory reserves its stock.</summary>
public sealed record OrderPlacedIntegrationEvent(
    Guid EventId, Guid OrderId, Guid CustomerId, IReadOnlyList<OrderedItem> Items, DateTimeOffset OccurredAt);

/// <summary>An order was cancelled (by the customer, support or the overdue job). Inventory releases its stock.</summary>
public sealed record OrderCancelledIntegrationEvent(
    Guid EventId, Guid OrderId, IReadOnlyList<OrderedItem> Items, DateTimeOffset OccurredAt);
