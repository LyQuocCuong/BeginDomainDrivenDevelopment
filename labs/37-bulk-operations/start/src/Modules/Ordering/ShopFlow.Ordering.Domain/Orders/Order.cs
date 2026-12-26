using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders.Cancellation;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.Ordering.Domain.Orders.Shipping;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// Aggregate root of the Ordering context. The order and its lines are ONE consistency boundary:
/// nobody outside can touch a line except through these methods, so the invariants below always hold.
/// <list type="bullet">
///   <item>Lines can only change while the order is a draft (ticket SF-1104: shipped orders were being edited).</item>
///   <item>One SKU = one line; at most <see cref="MaxLines"/> lines.</item>
///   <item>Every line is in the order's currency.</item>
///   <item>An order can only be placed with at least one line and a total above zero.</item>
///   <item>Lab 21: status only moves along a row of <see cref="OrderLifecycle"/> — Draft → AwaitingPayment → Paid →
///         Packed → Shipped → Delivered → ReturnRequested → Returned, with Cancelled and Refunded as the two ends.</item>
///   <item>Lab 18: refunds never exceed what was paid; a fully refunded order is Refunded.</item>
/// </list>
/// Lab 21: until Lab 20 every method carried its own status guard (<c>Status is Paid or Shipped</c>, repeated in
/// Refund, RefundableAmount and Cancel). Adding Packed/Delivered/returns would have meant hunting for every guard.
/// Now each method asks the lifecycle table, and keeps only what is really its own: amounts, pricing, events.
/// Lab 09: the order refers to its customer by <see cref="CustomerId"/>, never by holding the Customer object —
/// Customer, Cart and Order are three separate aggregates, each saved in its own transaction.
/// Lab 13: commands that a customer can legitimately get refused (order already paid, wrong amount…) RETURN a Result
/// with an error from <see cref="OrderErrors"/> instead of throwing — the refusal is part of the method signature.
/// </summary>
public sealed class Order : AggregateRoot<OrderId>
{
    public const int MaxLines = 20;

    private readonly List<OrderLine> _lines = [];

    private Order(OrderId id, CustomerId customerId, Email customerEmail, Currency currency) : base(id)
    {
        CustomerId = customerId;
        CustomerEmail = customerEmail;
        Currency = currency;
        RefundedAmount = Money.Zero(currency);
    }

    public CustomerId CustomerId { get; }

    // A copy taken at checkout (where to send the receipt), not a link to the live Customer aggregate.
    public Email CustomerEmail { get; }
    public Currency Currency { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;

    // A read-only WRAPPER, not the list itself: `(List<OrderLine>)order.Lines` must not give the list back.
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    /// <summary>Sum of the lines (the subtotal).</summary>
    public Money TotalAmount => _lines.Aggregate(Money.Zero(Currency), (total, line) => total + line.LineTotal);

    /// <summary>The price agreed when the order was placed (discount, shipping). Null while Draft.</summary>
    public PriceQuote? Price { get; private set; }

    /// <summary>What the customer must pay: the quoted total once placed.</summary>
    public Money AmountDue => Price?.Total ?? TotalAmount;

    /// <summary>
    /// Lab 26: when the order was placed (UTC) — the start of the payment window. Null while Draft, and for orders placed
    /// before Lab 26 recorded it (existing rows: the migration cannot invent a time).
    /// </summary>
    public DateTimeOffset? PlacedAt { get; private set; }

    /// <summary>Lab 18: how much of the payment has already been given back.</summary>
    public Money RefundedAmount { get; private set; }

    /// <summary>What can still be refunded.</summary>
    public Money RefundableAmount =>
        OrderLifecycle.CanFire(Status, OrderTrigger.RefundPartially) ? AmountDue - RefundedAmount : Money.Zero(Currency);

    /// <summary>Lab 21: what can be done with the order now (back-office buttons, API hints).</summary>
    public IReadOnlyList<OrderTrigger> PermittedTriggers => OrderLifecycle.PermittedTriggers(Status);

    /// <summary>Lab 37: set when a marketplace sold this order for us; null for our own shop.</summary>
    public MarketplaceReference? MarketplaceReference { get; private set; }

    /// <summary>Lab 37: closed long ago and hidden from the back-office list. Null = not archived.</summary>
    public DateTimeOffset? ArchivedAt { get; private set; }

    public static Order StartCheckout(CustomerId customerId, Email customerEmail) =>
        new(OrderId.New(), customerId, customerEmail, Currency.Vnd);

    /// <summary>
    /// Lab 37 — a FACTORY for an order somebody else already sold: the price is the one the marketplace agreed with the
    /// buyer (no discount of ours, no shipping), and the same invariants hold as for every order — lines, currency, a
    /// total above zero. <paramref name="account"/> is the marketplace itself, which transfers the money within the usual
    /// payment window. It raises <see cref="MarketplaceOrderImported"/>, not OrderPlaced: nobody at OUR checkout is
    /// waiting for a confirmation e-mail, and there is no cart to clear.
    /// </summary>
    public static Result<Order> ImportFromMarketplace(MarketplaceReference reference, CustomerId account, Email buyer,
        IEnumerable<OrderLine> lines, DateTimeOffset now)
    {
        var order = new Order(OrderId.New(), account, buyer, Currency.Vnd) { MarketplaceReference = reference };
        // TODO Lab 37 (2): add every line through AddLine (give its error back), then Place at list price at `now`.
        //   The invariants of an order hold for the marketplace too — do not set the fields directly.
        _ = (lines, now, order);
        return OrderErrors.Empty;
    }

    public Result AddLine(Sku sku, Quantity quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Draft) return OrderErrors.CannotModifyLines(Status);
        if (unitPrice.Currency != Currency) return OrderErrors.CurrencyMismatch(Currency, unitPrice.Currency);

        var index = IndexOf(sku);
        if (index >= 0)
        {
            if (_lines[index].UnitPrice != unitPrice) return OrderErrors.SkuAtDifferentPrice(sku);
            _lines[index] = _lines[index].Increase(quantity);
            return Result.Success();
        }

        if (_lines.Count >= MaxLines) return OrderErrors.TooManyLines;
        _lines.Add(new OrderLine(sku, quantity, unitPrice));
        return Result.Success();
    }

    public Result ChangeQuantity(Sku sku, Quantity quantity)
    {
        if (Status != OrderStatus.Draft) return OrderErrors.CannotModifyLines(Status);
        var index = IndexOf(sku);
        if (index < 0) return OrderErrors.LineNotFound(sku);

        _lines[index] = _lines[index] with { Quantity = quantity };
        return Result.Success();
    }

    public Result RemoveLine(Sku sku)
    {
        if (Status != OrderStatus.Draft) return OrderErrors.CannotModifyLines(Status);
        var index = IndexOf(sku);
        if (index < 0) return OrderErrors.LineNotFound(sku);

        _lines.RemoveAt(index);
        return Result.Success();
    }

    /// <summary>Place at list price (no discount, no shipping) — internal orders and tests.</summary>
    public Result Place(DateTimeOffset? placedAt = null) => Place(PriceQuote.AtListPrice(TotalAmount), placedAt);

    /// <summary>
    /// Place with prices from the PricingService. The domain service is passed IN (double dispatch): the order asks it
    /// for a quote of ITSELF, so the quote can never belong to another order or to an older version of the lines.
    /// Lab 23: the customer (not only her tier) is passed in, because a promotion rule may look at her history.
    /// Order only READS her through the pricing service — the two aggregates still change in separate transactions.
    /// </summary>
    /// <param name="now">The shop's local time (Lab 26): its date decides which coupons are valid, the instant starts
    /// the payment window.</param>
    public Result Place(PricingService pricing, Customer customer, IReadOnlyCollection<Coupon>? coupons, DateTimeOffset now,
        Delivery? delivery = null, IEnumerable<Promotion>? promotions = null)
    {
        if (!OrderLifecycle.CanFire(Status, OrderTrigger.Place)) return OrderErrors.CannotModifyLines(Status);

        var quote = pricing.Quote(this, customer, coupons, DateOnly.FromDateTime(now.DateTime), delivery, promotions);
        return quote.IsFailure ? quote.Error : Place(quote.Value, now);
    }

    private Result Place(PriceQuote quote, DateTimeOffset? placedAt)
    {
        if (!OrderLifecycle.CanFire(Status, OrderTrigger.Place)) return OrderErrors.CannotModifyLines(Status);
        if (_lines.Count == 0) return OrderErrors.Empty;
        if (TotalAmount == Money.Zero(Currency)) return OrderErrors.ZeroTotal;

        Price = quote;
        PlacedAt = placedAt?.ToUniversalTime();
        Move(OrderTrigger.Place);
        // TODO Lab 37 (2): an order with a MarketplaceReference raises MarketplaceOrderImported instead.
        //   OrderPlaced sends an e-mail and clears a cart — once per row of a 5 000-row file.
        Raise(new OrderPlaced(Id, CustomerId, AmountDue, [.. _lines]));
        return Result.Success();
    }

    public Result ConfirmPayment(Money amountReceived)
    {
        if (!OrderLifecycle.CanFire(Status, OrderTrigger.ConfirmPayment)) return OrderErrors.NotAwaitingPayment;
        if (amountReceived != AmountDue) return OrderErrors.AmountMismatch(AmountDue, amountReceived);

        Move(OrderTrigger.ConfirmPayment);
        Raise(new OrderPaid(Id, CustomerId, amountReceived));
        return Result.Success();
    }

    /// <summary>Lab 21: the warehouse packed the parcel.</summary>
    public Result Pack() => Fire(OrderTrigger.Pack, OrderErrors.NotPaid, new OrderPacked(Id, CustomerId));

    public Result Ship() => Fire(OrderTrigger.Ship, OrderErrors.NotPacked, new OrderShipped(Id, CustomerId));

    /// <summary>Lab 21: the carrier confirmed the delivery.</summary>
    public Result Deliver() => Fire(OrderTrigger.Deliver, OrderErrors.NotShipped, new OrderDelivered(Id, CustomerId));

    /// <summary>Lab 21: the customer asks to send the order back.</summary>
    public Result RequestReturn(string reason) =>
        string.IsNullOrWhiteSpace(reason)
            ? OrderErrors.ReasonRequired
            : Fire(OrderTrigger.RequestReturn, OrderErrors.NotDelivered, new OrderReturnRequested(Id, CustomerId, reason));

    /// <summary>Lab 21: the warehouse received the returned goods — the money can now be refunded.</summary>
    public Result ReceiveReturn() =>
        Fire(OrderTrigger.ReceiveReturn, OrderErrors.NoReturnRequested, new OrderReturned(Id, CustomerId));

    /// <summary>Lab 21: support refuses the return (e.g. outside the return window) — the order is simply delivered again.</summary>
    public Result RejectReturn(string reason) =>
        string.IsNullOrWhiteSpace(reason)
            ? OrderErrors.ReasonRequired
            : Fire(OrderTrigger.RejectReturn, OrderErrors.NoReturnRequested, new OrderReturnRejected(Id, CustomerId, reason));

    /// <summary>
    /// Lab 18 — gives back part or all of the payment. The invariant "never more than was paid" is checked against the
    /// state THIS instance was loaded with: two staff members refunding at the same moment both see the old
    /// RefundedAmount and both pass. Only optimistic concurrency at save time can catch that (see EfUnitOfWork).
    /// </summary>
    public Result Refund(Money amount, string reason)
    {
        if (!OrderLifecycle.CanFire(Status, OrderTrigger.RefundPartially)) return OrderErrors.NotRefundable(Status);
        if (amount.Currency != Currency) return OrderErrors.CurrencyMismatch(Currency, amount.Currency);
        if (amount == Money.Zero(Currency)) return OrderErrors.RefundNotPositive;
        if (amount > RefundableAmount) return OrderErrors.RefundExceedsPaid(RefundableAmount);

        RefundedAmount += amount;
        Move(RefundedAmount == AmountDue ? OrderTrigger.RefundInFull : OrderTrigger.RefundPartially);
        Raise(new OrderRefunded(Id, CustomerId, amount, reason));
        return Result.Success();
    }

    /// <summary>
    /// Lab 26 — there is no Cancel() without a policy: whoever cancels must say who they are, so no caller can forget
    /// the rule. The ORDER checks what is its own (the lifecycle); the POLICY checks what depends on the requester,
    /// and is handed the order itself (double dispatch) — the order decides when to ask, the policy what to answer.
    /// </summary>
    public Result Cancel(ICancellationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (Status == OrderStatus.Cancelled) return OrderErrors.AlreadyCancelled;
        if (!OrderLifecycle.CanFire(Status, OrderTrigger.Cancel)) return OrderErrors.AlreadyPaid;

        var allowed = policy.Allows(this);
        if (allowed.IsFailure) return allowed;

        Move(OrderTrigger.Cancel);
        Raise(new OrderCancelled(Id, CustomerId, policy.CancelledBy, policy.Reason, [.. _lines]));
        return Result.Success();
    }

    /// <summary>Lab 37: hide a closed order from the daily list. No event: nobody reacts to it.</summary>
    public Result Archive(DateTimeOffset now)
    {
        if (!new ArchivableOrder(now).IsSatisfiedBy(this)) return OrderErrors.NotArchivable;
        ArchivedAt = now.ToUniversalTime();
        return Result.Success();
    }

    /// <summary>Lab 21: a transition with nothing else to check — ask the table, move, record the event.</summary>
    private Result Fire(OrderTrigger trigger, Error refusal, IDomainEvent happened)
    {
        if (!OrderLifecycle.CanFire(Status, trigger)) return refusal;

        Move(trigger);
        Raise(happened);
        return Result.Success();
    }

    /// <summary>The ONLY place that writes <see cref="Status"/>: a move that is not a row of the table is a bug.</summary>
    private void Move(OrderTrigger trigger) =>
        Status = OrderLifecycle.Next(Status, trigger)
                 ?? throw new InvalidOperationException($"No transition {Status} --{trigger}--> in OrderLifecycle.");

    private int IndexOf(Sku sku) => _lines.FindIndex(l => l.Sku == sku);
}
