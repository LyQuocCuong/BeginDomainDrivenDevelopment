using ShopFlow.Ordering.Domain.Orders.Cancellation;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders;

// Domain events of the Order aggregate. Past tense, immutable, only ids and values — never the aggregate itself.

public sealed record OrderPlaced(OrderId OrderId, CustomerId CustomerId, Money AmountDue) : IDomainEvent;

public sealed record OrderPaid(OrderId OrderId, CustomerId CustomerId, Money AmountPaid) : IDomainEvent;

public sealed record OrderShipped(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

/// <summary>Lab 26: who cancelled and why — the customer e-mail, the reports and support all need it.</summary>
public sealed record OrderCancelled(OrderId OrderId, CustomerId CustomerId, CancelledBy CancelledBy, string Reason) : IDomainEvent;

public sealed record OrderRefunded(OrderId OrderId, CustomerId CustomerId, Money Amount, string Reason) : IDomainEvent;

// Lab 21: fulfilment and returns.

public sealed record OrderPacked(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

public sealed record OrderDelivered(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

public sealed record OrderReturnRequested(OrderId OrderId, CustomerId CustomerId, string Reason) : IDomainEvent;

public sealed record OrderReturnRejected(OrderId OrderId, CustomerId CustomerId, string Reason) : IDomainEvent;

public sealed record OrderReturned(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;
