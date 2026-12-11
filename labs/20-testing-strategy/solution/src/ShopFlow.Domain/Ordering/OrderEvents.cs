using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

// Domain events of the Order aggregate. Past tense, immutable, only ids and values — never the aggregate itself.

public sealed record OrderPlaced(OrderId OrderId, CustomerId CustomerId, Money AmountDue) : IDomainEvent;

public sealed record OrderPaid(OrderId OrderId, CustomerId CustomerId, Money AmountPaid) : IDomainEvent;

public sealed record OrderShipped(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

public sealed record OrderCancelled(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

public sealed record OrderRefunded(OrderId OrderId, CustomerId CustomerId, Money Amount, string Reason) : IDomainEvent;
