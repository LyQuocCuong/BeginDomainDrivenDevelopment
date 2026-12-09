namespace ShopFlow.EventCatalog.Payment;

public sealed record PaymentRequested(Guid OrderId, decimal Amount, string Method, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Pivotal: the full amount is secured. Fulfillment may start (except COD — hotspot H2).</summary>
[Pivotal]
public sealed record PaymentConfirmed(Guid OrderId, decimal Amount, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record PaymentFailed(Guid OrderId, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record BankTransferReconciled(Guid OrderId, string BankReference, decimal Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record CashOnDeliveryCollected(Guid OrderId, decimal Amount, string CarrierStatementId,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record RefundIssued(Guid OrderId, decimal Amount, DateTimeOffset OccurredAt) : IDomainEvent;
