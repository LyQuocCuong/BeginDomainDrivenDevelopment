using ShopFlow.Ordering.Domain.Orders.Cancellation;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders;

// Domain events of the Order aggregate. Past tense, immutable, only ids and values — never the aggregate itself.

/// <summary>Lab 28: carries the lines (values) — other modules need them, and the outbox is written BEFORE the commit, when
/// the order cannot be read back from the database yet.</summary>
public sealed record OrderPlaced(OrderId OrderId, CustomerId CustomerId, Money AmountDue, IReadOnlyList<OrderLine> Lines) : IDomainEvent;

/// <summary>
/// Lab 37: a marketplace sold an order for us. A different FACT from <see cref="OrderPlaced"/>, so different reactions: the
/// stock must be held, but no e-mail is sent and no cart is cleared — for a file of 5 000 orders that is 5 000 e-mails less.
/// </summary>
public sealed record MarketplaceOrderImported(
    OrderId OrderId, CustomerId CustomerId, MarketplaceReference Reference, IReadOnlyList<OrderLine> Lines) : IDomainEvent;

public sealed record OrderPaid(OrderId OrderId, CustomerId CustomerId, Money AmountPaid) : IDomainEvent;

public sealed record OrderShipped(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

/// <summary>Lab 26: who cancelled and why — the customer e-mail, the reports and support all need it. Lab 28: and the lines.</summary>
public sealed record OrderCancelled(
    OrderId OrderId, CustomerId CustomerId, CancelledBy CancelledBy, string Reason, IReadOnlyList<OrderLine> Lines) : IDomainEvent;

public sealed record OrderRefunded(OrderId OrderId, CustomerId CustomerId, Money Amount, string Reason) : IDomainEvent;

// Lab 21: fulfilment and returns.

public sealed record OrderPacked(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

public sealed record OrderDelivered(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;

public sealed record OrderReturnRequested(OrderId OrderId, CustomerId CustomerId, string Reason) : IDomainEvent;

public sealed record OrderReturnRejected(OrderId OrderId, CustomerId CustomerId, string Reason) : IDomainEvent;

public sealed record OrderReturned(OrderId OrderId, CustomerId CustomerId) : IDomainEvent;
