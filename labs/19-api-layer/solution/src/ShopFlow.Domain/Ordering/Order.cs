using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// Aggregate root of the Ordering context. The order and its lines are ONE consistency boundary:
/// nobody outside can touch a line except through these methods, so the invariants below always hold.
/// <list type="bullet">
///   <item>Lines can only change while the order is a draft (ticket SF-1104: shipped orders were being edited).</item>
///   <item>One SKU = one line; at most <see cref="MaxLines"/> lines.</item>
///   <item>Every line is in the order's currency.</item>
///   <item>An order can only be placed with at least one line and a total above zero.</item>
///   <item>Status only moves along Draft → AwaitingPayment → Paid → Shipped (or → Cancelled before payment).</item>
///   <item>Lab 18: refunds never exceed what was paid; a fully refunded order is Refunded.</item>
/// </list>
/// Lab 21 compares this enum + guards with the State pattern and a state machine.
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

    /// <summary>Lab 18: how much of the payment has already been given back.</summary>
    public Money RefundedAmount { get; private set; }

    /// <summary>What can still be refunded.</summary>
    public Money RefundableAmount => Status is OrderStatus.Paid or OrderStatus.Shipped ? AmountDue - RefundedAmount : Money.Zero(Currency);

    public static Order StartCheckout(CustomerId customerId, Email customerEmail) =>
        new(OrderId.New(), customerId, customerEmail, Currency.Vnd);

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
    public Result Place() => Place(PriceQuote.AtListPrice(TotalAmount));

    /// <summary>
    /// Place with prices from the PricingService. The domain service is passed IN (double dispatch): the order asks it
    /// for a quote of ITSELF, so the quote can never belong to another order or to an older version of the lines.
    /// </summary>
    public Result Place(PricingService pricing, CustomerTier tier, Coupon? coupon, DateOnly today)
    {
        if (Status != OrderStatus.Draft) return OrderErrors.CannotModifyLines(Status);

        var quote = pricing.Quote(this, tier, coupon, today);
        return quote.IsFailure ? quote.Error : Place(quote.Value);
    }

    private Result Place(PriceQuote quote)
    {
        if (Status != OrderStatus.Draft) return OrderErrors.CannotModifyLines(Status);
        if (_lines.Count == 0) return OrderErrors.Empty;
        if (TotalAmount == Money.Zero(Currency)) return OrderErrors.ZeroTotal;

        Price = quote;
        Status = OrderStatus.AwaitingPayment;
        Raise(new OrderPlaced(Id, CustomerId, AmountDue));
        return Result.Success();
    }

    public Result ConfirmPayment(Money amountReceived)
    {
        if (Status != OrderStatus.AwaitingPayment) return OrderErrors.NotAwaitingPayment;
        if (amountReceived != AmountDue) return OrderErrors.AmountMismatch(AmountDue, amountReceived);

        Status = OrderStatus.Paid;
        Raise(new OrderPaid(Id, CustomerId, amountReceived));
        return Result.Success();
    }

    public Result Ship()
    {
        if (Status != OrderStatus.Paid) return OrderErrors.NotPaid;

        Status = OrderStatus.Shipped;
        Raise(new OrderShipped(Id, CustomerId));
        return Result.Success();
    }

    /// <summary>
    /// Lab 18 — gives back part or all of the payment. The invariant "never more than was paid" is checked against the
    /// state THIS instance was loaded with: two staff members refunding at the same moment both see the old
    /// RefundedAmount and both pass. Only optimistic concurrency at save time can catch that (see EfUnitOfWork).
    /// </summary>
    public Result Refund(Money amount, string reason)
    {
        if (Status is not (OrderStatus.Paid or OrderStatus.Shipped)) return OrderErrors.NotRefundable(Status);
        if (amount.Currency != Currency) return OrderErrors.CurrencyMismatch(Currency, amount.Currency);
        if (amount == Money.Zero(Currency)) return OrderErrors.RefundNotPositive;
        if (amount > RefundableAmount) return OrderErrors.RefundExceedsPaid(RefundableAmount);

        RefundedAmount += amount;
        if (RefundedAmount == AmountDue) Status = OrderStatus.Refunded;
        Raise(new OrderRefunded(Id, CustomerId, amount, reason));
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Refunded) return OrderErrors.AlreadyPaid;
        if (Status == OrderStatus.Cancelled) return OrderErrors.AlreadyCancelled;

        Status = OrderStatus.Cancelled;
        Raise(new OrderCancelled(Id, CustomerId));
        return Result.Success();
    }

    private int IndexOf(Sku sku) => _lines.FindIndex(l => l.Sku == sku);
}
