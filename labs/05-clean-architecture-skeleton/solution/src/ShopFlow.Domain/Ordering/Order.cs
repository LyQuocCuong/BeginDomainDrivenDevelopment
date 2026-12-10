using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// The Order from Lab 01, now living in the Domain layer. It knows nothing about HTTP, EF Core or DI.
/// Labs 06–13 grow it into a proper aggregate (Money, OrderId, invariants, events, Result).
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    private Order(Guid id, string customerEmail)
    {
        Id = id;
        CustomerEmail = customerEmail;
    }

    public Guid Id { get; }
    public string CustomerEmail { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public IReadOnlyList<OrderLine> Lines => _lines;
    public decimal TotalAmount => _lines.Sum(l => l.LineTotal);

    public static Order StartCheckout(string customerEmail) => new(Guid.NewGuid(), customerEmail);

    public void AddLine(string sku, int quantity, decimal unitPrice)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Lines can only be added while the order is a draft.");
        if (quantity <= 0)
            throw new DomainException("A line must have a quantity of at least one.");
        _lines.Add(new OrderLine(sku, quantity, unitPrice));
    }

    public void Place()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only a draft order can be placed.");
        if (_lines.Count == 0)
            throw new DomainException("An order needs at least one line to be placed.");
        Status = OrderStatus.AwaitingPayment;
    }

    public void ConfirmPayment(decimal amountReceived)
    {
        if (Status != OrderStatus.AwaitingPayment)
            throw new DomainException("Only an order awaiting payment can be paid.");
        if (amountReceived != TotalAmount)
            throw new DomainException("The amount received must match the order total.");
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
