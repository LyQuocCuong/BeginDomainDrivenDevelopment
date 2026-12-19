namespace ShopFlow.Ordering.Contracts;

// Lab 27: INTEGRATION events — the facts the Ordering module PUBLISHES for other modules. Unlike domain events
// (OrderPlaced, OrderCancelled in Ordering.Domain) they are a public contract:
//   • only primitives (Guid, string, int) — no Ordering value object leaks out (OrderId, Sku, Money…),
//   • immutable, past tense, self-contained (subscribers must not call back to ask "which lines?"),
//   • changed only in a backward-compatible way (add a field, never rename or remove one).
// Lab 29: they now cross RabbitMQ as JSON, named by their full .NET type name ("ShopFlow.Ordering.Contracts.…") —
// renaming a property, the type or its namespace is a BREAKING change for every consumer (IntegrationEventContractTests).

/// <summary>Lab 29: where Ordering publishes its events. Part of the contract: subscribers bind their queues to it.</summary>
public static class OrderingTopology
{
    /// <summary>A fanout exchange: every bound queue gets a copy of every Ordering event.</summary>
    public const string EventsExchange = "ordering.events";
}

/// <summary>One line of an order as other modules need it: which SKU, how many.</summary>
public sealed record OrderedItem(string Sku, int Quantity);

/// <summary>An order was placed and committed. Lab 31: it STARTS the order's fulfilment process (reserve → pay → confirm).</summary>
public sealed record OrderPlacedIntegrationEvent(
    Guid EventId, Guid OrderId, Guid CustomerId, IReadOnlyList<OrderedItem> Items, DateTimeOffset OccurredAt);

/// <summary>Lab 31: the customer paid the order. Ordering's own fulfilment process confirms the stock.</summary>
public sealed record OrderPaidIntegrationEvent(Guid EventId, Guid OrderId, DateTimeOffset OccurredAt);

/// <summary>
/// An order was cancelled (by the customer, support, the overdue job or the fulfilment process).
/// Lab 31: the fulfilment process releases its stock (Inventory no longer listens to this itself).
/// </summary>
public sealed record OrderCancelledIntegrationEvent(
    Guid EventId, Guid OrderId, IReadOnlyList<OrderedItem> Items, DateTimeOffset OccurredAt);
