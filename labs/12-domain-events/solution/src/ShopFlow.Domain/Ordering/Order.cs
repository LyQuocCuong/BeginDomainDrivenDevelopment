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

    public void AddLine(Sku sku, Quantity quantity, Money unitPrice)
    {
        EnsureDraft();
        if (unitPrice.Currency != Currency)
            throw new DomainException($"This order is priced in {Currency}, not {unitPrice.Currency}.");

        var index = IndexOf(sku);
        if (index >= 0)
        {
            if (_lines[index].UnitPrice != unitPrice)
                throw new DomainException($"{sku} is already in the order at a different price.");
            _lines[index] = _lines[index].Increase(quantity);
            return;
        }

        if (_lines.Count >= MaxLines)
            throw new DomainException($"An order can have at most {MaxLines} lines.");
        _lines.Add(new OrderLine(sku, quantity, unitPrice));
    }

    public void ChangeQuantity(Sku sku, Quantity quantity)
    {
        EnsureDraft();
        var index = RequireLine(sku);
        _lines[index] = _lines[index] with { Quantity = quantity };
    }

    public void RemoveLine(Sku sku)
    {
        EnsureDraft();
        _lines.RemoveAt(RequireLine(sku));
    }

    /// <summary>Place at list price (no discount, no shipping) — internal orders and tests.</summary>
    public void Place() => Place(PriceQuote.AtListPrice(TotalAmount));

    /// <summary>
    /// Place with prices from the PricingService. The domain service is passed IN (double dispatch): the order asks it
    /// for a quote of ITSELF, so the quote can never belong to another order or to an older version of the lines.
    /// </summary>
    public void Place(PricingService pricing, CustomerTier tier, Coupon? coupon, DateOnly today)
    {
        EnsureDraft();
        Place(pricing.Quote(this, tier, coupon, today));
    }

    private void Place(PriceQuote quote)
    {
        EnsureDraft();
        if (_lines.Count == 0)
            throw new DomainException("An order needs at least one line to be placed.");
        if (TotalAmount == Money.Zero(Currency))
            throw new DomainException("An order with a total of zero cannot be placed.");
        Price = quote;
        Status = OrderStatus.AwaitingPayment;
        Raise(new OrderPlaced(Id, CustomerId, AmountDue));
    }

    public void ConfirmPayment(Money amountReceived)
    {
        if (Status != OrderStatus.AwaitingPayment)
            throw new DomainException("Only an order awaiting payment can be paid.");
        if (amountReceived != AmountDue)
            throw new DomainException($"The amount received ({amountReceived}) must match the amount due ({AmountDue}).");
        Status = OrderStatus.Paid;
        Raise(new OrderPaid(Id, CustomerId, amountReceived));
    }

    public void Ship()
    {
        if (Status != OrderStatus.Paid)
            throw new DomainException("Only a paid order can be shipped.");
        Status = OrderStatus.Shipped;
        Raise(new OrderShipped(Id, CustomerId));
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Paid or OrderStatus.Shipped)
            throw new DomainException("A paid order cannot be cancelled; it must be refunded.");
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("The order is already cancelled.");
        Status = OrderStatus.Cancelled;
        Raise(new OrderCancelled(Id, CustomerId));
    }

    private void EnsureDraft()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException($"The lines of an order that is {Status} can no longer be changed.");
    }

    private int IndexOf(Sku sku) => _lines.FindIndex(l => l.Sku == sku);

    private int RequireLine(Sku sku)
    {
        var index = IndexOf(sku);
        return index >= 0 ? index : throw new DomainException($"The order has no line for {sku}.");
    }
}
