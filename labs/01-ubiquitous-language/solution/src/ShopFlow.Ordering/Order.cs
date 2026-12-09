namespace ShopFlow.Ordering;

/// <summary>
/// An order as ShopFlow's people talk about it: a customer starts a checkout, adds lines, places the order,
/// pays it, or cancels it before paying. Every method is a verb from the glossary.
/// (This is a first, language-focused version. Lab 08 turns it into a proper Aggregate.)
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    private Order(string customerEmail)
    {
        CustomerEmail = customerEmail;
        Status = OrderStatus.Draft;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public string CustomerEmail { get; }
    public OrderStatus Status { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines;
    public decimal TotalAmount => _lines.Sum(l => l.LineTotal);

    /// <summary>The warehouse may pick an order only once it is paid.</summary>
    public bool IsReadyForFulfillment => Status == OrderStatus.Paid;

    public static Order StartCheckout(string customerEmail) => new(customerEmail);

    public void AddLine(string sku, int quantity, decimal unitPrice)
    {
        if (Status != OrderStatus.Draft)
            throw new OrderingRuleViolation("Lines can only be added while the order is a draft.");
        if (quantity <= 0)
            throw new OrderingRuleViolation("A line must have a quantity of at least one.");

        _lines.Add(new OrderLine(sku, quantity, unitPrice));
    }

    public void Place()
    {
        if (Status != OrderStatus.Draft)
            throw new OrderingRuleViolation("Only a draft order can be placed.");
        if (_lines.Count == 0)
            throw new OrderingRuleViolation("An order needs at least one line to be placed.");

        Status = OrderStatus.AwaitingPayment;
    }

    public void ConfirmPayment(decimal amountReceived)
    {
        if (Status != OrderStatus.AwaitingPayment)
            throw new OrderingRuleViolation("Only an order awaiting payment can be paid.");
        if (amountReceived != TotalAmount)
            throw new OrderingRuleViolation(
                $"The amount received ({amountReceived:N0}) must match the order total ({TotalAmount:N0}).");

        Status = OrderStatus.Paid;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Paid)
            throw new OrderingRuleViolation("A paid order cannot be cancelled; it must be refunded.");
        if (Status == OrderStatus.Cancelled)
            throw new OrderingRuleViolation("The order is already cancelled.");

        Status = OrderStatus.Cancelled;
    }
}
