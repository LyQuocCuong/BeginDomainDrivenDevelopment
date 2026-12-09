namespace ShopFlow.EventCatalog.Ordering;

// Events discovered in the SF-1003 Event Storming workshop (see docs/event-storming-board.md).
// They describe business facts in the past tense; none of them says "Updated".

public sealed record ItemAddedToCart(Guid CartId, string Sku, int Quantity, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ItemRemovedFromCart(Guid CartId, string Sku, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record CouponApplied(Guid CartId, string CouponCode, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Pivotal: from here on prices are locked and ShopFlow owes the customer something.</summary>
[Pivotal]
public sealed record OrderPlaced(Guid OrderId, string CustomerEmail, decimal TotalAmount, string PaymentMethod,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record OrderCancelled(Guid OrderId, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>The payment deadline passed before any payment arrived (hotspot H1: 30 minutes or 24 hours?).</summary>
public sealed record UnpaidOrderExpired(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ReturnRequested(Guid OrderId, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;
