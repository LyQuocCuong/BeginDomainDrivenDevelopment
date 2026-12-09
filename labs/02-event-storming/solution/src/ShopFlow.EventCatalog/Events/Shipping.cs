namespace ShopFlow.EventCatalog.Shipping;

public sealed record OrderPicked(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record OrderPacked(Guid OrderId, decimal ParcelWeightKg, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Pivotal: the parcel was handed over to the carrier; the goods have left ShopFlow's warehouse.</summary>
[Pivotal]
public sealed record OrderShipped(Guid OrderId, string Carrier, string TrackingNumber, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record DeliveryFailed(Guid OrderId, int Attempt, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Pivotal: the customer has the goods; the 7-day return window starts.</summary>
[Pivotal]
public sealed record OrderDelivered(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ParcelReturnedToWarehouse(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;
