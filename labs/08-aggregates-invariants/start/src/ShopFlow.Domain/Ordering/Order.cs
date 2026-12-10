using ShopFlow.Domain.Common;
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
/// </summary>
public sealed class Order : Entity<OrderId>
{
    public const int MaxLines = 20;

    private readonly List<OrderLine> _lines = [];

    private Order(OrderId id, Email customerEmail, Currency currency) : base(id)
    {
        CustomerEmail = customerEmail;
        Currency = currency;
    }

    public Email CustomerEmail { get; }
    public Currency Currency { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;

    // TODO Lab 08: this hands out the list itself — `((ICollection<OrderLine>)order.Lines).Add(...)` bypasses every
    //              rule below. Expose a read-only wrapper instead (IReadOnlyCollection + _lines.AsReadOnly()).
    public IReadOnlyList<OrderLine> Lines => _lines;

    public Money TotalAmount => _lines.Aggregate(Money.Zero(Currency), (total, line) => total + line.LineTotal);

    public static Order StartCheckout(Email customerEmail) => new(OrderId.New(), customerEmail, Currency.Vnd);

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

        // TODO Lab 08: invariant — at most MaxLines lines (topping up an existing SKU does not count).
        _lines.Add(new OrderLine(sku, quantity, unitPrice));
    }

    // TODO Lab 08: draft only; the SKU must be in the order (RequireLine); replace the line (OrderLine is a value object).
    public void ChangeQuantity(Sku sku, Quantity quantity) => throw new NotImplementedException("TODO Lab 08");

    // TODO Lab 08: draft only; the SKU must be in the order.
    public void RemoveLine(Sku sku) => throw new NotImplementedException("TODO Lab 08");

    public void Place()
    {
        EnsureDraft();
        if (_lines.Count == 0)
            throw new DomainException("An order needs at least one line to be placed.");
        // TODO Lab 08: invariant — an order whose total is zero cannot be placed.
        Status = OrderStatus.AwaitingPayment;
    }

    public void ConfirmPayment(Money amountReceived)
    {
        if (Status != OrderStatus.AwaitingPayment)
            throw new DomainException("Only an order awaiting payment can be paid.");
        if (amountReceived != TotalAmount)
            throw new DomainException($"The amount received ({amountReceived}) must match the order total ({TotalAmount}).");
        Status = OrderStatus.Paid;
    }

    // TODO Lab 08: only a paid order can be shipped → Shipped.
    public void Ship() => throw new NotImplementedException("TODO Lab 08");

    public void Cancel()
    {
        // TODO Lab 08: a shipped order cannot be cancelled either.
        if (Status == OrderStatus.Paid)
            throw new DomainException("A paid order cannot be cancelled; it must be refunded.");
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("The order is already cancelled.");
        Status = OrderStatus.Cancelled;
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
