namespace ShopFlow.EventCatalog;

// First draft written by a developer BEFORE the Event Storming workshop, by looking at the database tables.
// TODO Lab 02: after the workshop (docs/interviews.md), replace these with real domain events:
//   - past tense, business meaning, one event per business fact (no "XxxUpdated" with a NewStatus string),
//   - mark the pivotal events of the order flow with [Pivotal],
//   - group them by the area (future bounded context) they belong to.
// EventNamingTests must turn green.

public sealed record CartUpdated(Guid CartId, string Json, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record CreateOrder(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record OrderUpdated(Guid OrderId, string NewStatus, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record StockChange(string Sku, int Delta, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record PaymentProcess(Guid OrderId, string GatewayCode, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ShipmentSaved(Guid OrderId, string TrackingNumber, DateTimeOffset OccurredAt) : IDomainEvent;
