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

    public static Order StartCheckout(CustomerId customerId, Email customerEmail) =>
        new(OrderId.New(), customerId, customerEmail, Currency.Vnd);

    public Result AddLine(Sku sku, Quantity quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Draft) throw new DomainException(OrderErrors.CannotModifyLines(Status).Message); // TODO Lab 13: return the error instead of throwing
        if (unitPrice.Currency != Currency) throw new DomainException(OrderErrors.CurrencyMismatch(Currency, unitPrice.Currency).Message); // TODO Lab 13: return the error instead of throwing

        var index = IndexOf(sku);
        if (index >= 0)
        {
            if (_lines[index].UnitPrice != unitPrice) throw new DomainException(OrderErrors.SkuAtDifferentPrice(sku).Message); // TODO Lab 13: return the error instead of throwing
            _lines[index] = _lines[index].Increase(quantity);
            return Result.Success();
        }

        if (_lines.Count >= MaxLines) throw new DomainException(OrderErrors.TooManyLines.Message); // TODO Lab 13: return the error instead of throwing
        _lines.Add(new OrderLine(sku, quantity, unitPrice));
        return Result.Success();
    }

    public Result ChangeQuantity(Sku sku, Quantity quantity)
    {
        if (Status != OrderStatus.Draft) throw new DomainException(OrderErrors.CannotModifyLines(Status).Message); // TODO Lab 13: return the error instead of throwing
        var index = IndexOf(sku);
        if (index < 0) throw new DomainException(OrderErrors.LineNotFound(sku).Message); // TODO Lab 13: return the error instead of throwing

        _lines[index] = _lines[index] with { Quantity = quantity };
        return Result.Success();
    }

    public Result RemoveLine(Sku sku)
    {
        if (Status != OrderStatus.Draft) throw new DomainException(OrderErrors.CannotModifyLines(Status).Message); // TODO Lab 13: return the error instead of throwing
        var index = IndexOf(sku);
        if (index < 0) throw new DomainException(OrderErrors.LineNotFound(sku).Message); // TODO Lab 13: return the error instead of throwing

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
        if (Status != OrderStatus.Draft) throw new DomainException(OrderErrors.CannotModifyLines(Status).Message); // TODO Lab 13: return the error instead of throwing

        var quote = pricing.Quote(this, tier, coupon, today);
        return quote.IsFailure ? quote.Error : Place(quote.Value);
    }

    private Result Place(PriceQuote quote)
    {
        if (Status != OrderStatus.Draft) throw new DomainException(OrderErrors.CannotModifyLines(Status).Message); // TODO Lab 13: return the error instead of throwing
        if (_lines.Count == 0) throw new DomainException(OrderErrors.Empty.Message); // TODO Lab 13: return the error instead of throwing
        if (TotalAmount == Money.Zero(Currency)) throw new DomainException(OrderErrors.ZeroTotal.Message); // TODO Lab 13: return the error instead of throwing

        Price = quote;
        Status = OrderStatus.AwaitingPayment;
        Raise(new OrderPlaced(Id, CustomerId, AmountDue));
        return Result.Success();
    }

    public Result ConfirmPayment(Money amountReceived)
    {
        if (Status != OrderStatus.AwaitingPayment) throw new DomainException(OrderErrors.NotAwaitingPayment.Message); // TODO Lab 13: return the error instead of throwing
        if (amountReceived != AmountDue) throw new DomainException(OrderErrors.AmountMismatch(AmountDue, amountReceived).Message); // TODO Lab 13: return the error instead of throwing

        Status = OrderStatus.Paid;
        Raise(new OrderPaid(Id, CustomerId, amountReceived));
        return Result.Success();
    }

    public Result Ship()
    {
        if (Status != OrderStatus.Paid) throw new DomainException(OrderErrors.NotPaid.Message); // TODO Lab 13: return the error instead of throwing

        Status = OrderStatus.Shipped;
        Raise(new OrderShipped(Id, CustomerId));
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status is OrderStatus.Paid or OrderStatus.Shipped) throw new DomainException(OrderErrors.AlreadyPaid.Message); // TODO Lab 13: return the error instead of throwing
        if (Status == OrderStatus.Cancelled) throw new DomainException(OrderErrors.AlreadyCancelled.Message); // TODO Lab 13: return the error instead of throwing

        Status = OrderStatus.Cancelled;
        Raise(new OrderCancelled(Id, CustomerId));
        return Result.Success();
    }

    private int IndexOf(Sku sku) => _lines.FindIndex(l => l.Sku == sku);
}
