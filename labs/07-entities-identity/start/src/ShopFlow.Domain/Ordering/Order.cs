using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// Lab 06: primitive obsession is gone. The order talks in Email, Sku, Quantity and Money, so it cannot be given
/// a negative quantity, an empty SKU or an amount in the wrong currency — those are rejected before they get here.
/// Labs 07–13 keep growing it into a proper aggregate (OrderId, invariants, events, Result).
/// </summary>
// TODO Lab 07: make Order an entity — `public sealed class Order : Entity<OrderId>`:
//   - remove the Guid Id property, pass `OrderId.New()` to `base(id)` from the private constructor;
//   - then follow the compiler: IOrderRepository, InMemoryOrderRepository and the three handlers
//     (Application keeps Guid in commands/DTOs and converts at the boundary: `new OrderId(guid)`, `order.Id.Value`).
public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    private Order(Guid id, Email customerEmail, Currency currency)
    {
        Id = id;
        CustomerEmail = customerEmail;
        Currency = currency;
    }

    public Guid Id { get; }
    public Email CustomerEmail { get; }
    public Currency Currency { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public IReadOnlyList<OrderLine> Lines => _lines;

    public Money TotalAmount => _lines.Aggregate(Money.Zero(Currency), (total, line) => total + line.LineTotal);

    public static Order StartCheckout(Email customerEmail) => new(Guid.NewGuid(), customerEmail, Currency.Vnd);

    public void AddLine(Sku sku, Quantity quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Lines can only be added while the order is a draft.");
        if (unitPrice.Currency != Currency)
            throw new DomainException($"This order is priced in {Currency}, not {unitPrice.Currency}.");

        // Sku is a value object, so "ip16-128" and "IP16-128" find the same line.
        var index = _lines.FindIndex(l => l.Sku == sku);
        if (index < 0)
        {
            _lines.Add(new OrderLine(sku, quantity, unitPrice));
            return;
        }

        if (_lines[index].UnitPrice != unitPrice)
            throw new DomainException($"{sku} is already in the order at a different price.");
        _lines[index] = _lines[index].Increase(quantity);
    }

    public void Place()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only a draft order can be placed.");
        if (_lines.Count == 0)
            throw new DomainException("An order needs at least one line to be placed.");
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

    public void Cancel()
    {
        if (Status == OrderStatus.Paid)
            throw new DomainException("A paid order cannot be cancelled; it must be refunded.");
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("The order is already cancelled.");
        Status = OrderStatus.Cancelled;
    }
}
