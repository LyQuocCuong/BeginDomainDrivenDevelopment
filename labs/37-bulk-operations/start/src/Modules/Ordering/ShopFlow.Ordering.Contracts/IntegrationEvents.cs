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
    /// <summary>
    /// Lab 36: a TOPIC exchange — each event is published with its routing key (<see cref="Topics"/>) and a subscriber
    /// binds its queue to the keys it HANDLES. Lab 29–35 used a fanout "ordering.events": with a second subscriber in the
    /// same process (Loyalty), every queue received every event and ran every handler of it (the saga twice).
    /// A new name, because RabbitMQ refuses to redeclare an existing exchange with another type.
    /// </summary>
    public const string EventsExchange = "ordering.events.topic";

    /// <summary>The routing keys — part of the contract, like the event types themselves.</summary>
    public static class Topics
    {
        public const string OrderPlaced = "order.placed";
        public const string OrderPaid = "order.paid";
        public const string OrderCancelled = "order.cancelled";
        public const string OrderRefunded = "order.refunded";
    }
}

/// <summary>One line of an order as other modules need it: which SKU, how many.</summary>
public sealed record OrderedItem(string Sku, int Quantity);

/// <summary>An order was placed and committed. Lab 31: it STARTS the order's fulfilment process (reserve → pay → confirm).</summary>
public sealed record OrderPlacedIntegrationEvent(
    Guid EventId, Guid OrderId, Guid CustomerId, IReadOnlyList<OrderedItem> Items, DateTimeOffset OccurredAt);

/// <summary>
/// Lab 31: the customer paid the order. Ordering's own fulfilment process confirms the stock.
/// Lab 36: the Loyalty context earns points from it, so the event now says WHO paid and HOW MUCH. Added at the END, with
/// defaults — a backward-compatible change: a message written before Lab 36 still reads (CustomerId empty, amount 0) and
/// the old positional constructor calls still compile.
/// </summary>
public sealed record OrderPaidIntegrationEvent(
    Guid EventId, Guid OrderId, DateTimeOffset OccurredAt, Guid CustomerId = default, decimal AmountPaid = 0m, string Currency = "VND");

/// <summary>
/// Lab 36: money went back to the customer for (part of) a paid order. The Loyalty context takes back the points that
/// money had earned. Several refunds of one order are several events: <see cref="EventId"/> tells them apart.
/// </summary>
public sealed record OrderRefundedIntegrationEvent(
    Guid EventId, Guid OrderId, Guid CustomerId, decimal Amount, string Currency, DateTimeOffset OccurredAt);

/// <summary>
/// An order was cancelled (by the customer, support, the overdue job or the fulfilment process).
/// Lab 31: the fulfilment process releases its stock (Inventory no longer listens to this itself).
/// </summary>
public sealed record OrderCancelledIntegrationEvent(
    Guid EventId, Guid OrderId, IReadOnlyList<OrderedItem> Items, DateTimeOffset OccurredAt);
