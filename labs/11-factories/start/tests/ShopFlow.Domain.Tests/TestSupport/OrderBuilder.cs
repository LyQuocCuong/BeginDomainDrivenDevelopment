using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Tests.TestSupport;

/// <summary>
/// Test Data Builder: tests say only what matters to them ("a paid order with an iPhone") and get a valid order.
/// It drives the REAL domain methods (AddLine, Place, ConfirmPayment, Ship…), so it can never build an order the
/// domain itself would refuse. (Lab 20 grows this into a full test toolkit.)
/// </summary>
public sealed class OrderBuilder
{
    private CustomerId _customerId = CustomerId.New();
    private Email _email = new("an@example.com");
    private readonly List<(Sku Sku, Quantity Quantity, Money UnitPrice)> _lines = [];
    private OrderStatus _status = OrderStatus.Draft;

    public static OrderBuilder AnOrder() => new();

    public OrderBuilder For(CustomerId customerId, string email = "an@example.com")
    {
        _customerId = customerId;
        _email = new Email(email);
        return this;
    }

    public OrderBuilder WithLine(string sku, int quantity = 1, decimal unitPrice = 100_000m)
    {
        _lines.Add((new Sku(sku), new Quantity(quantity), Money.Vnd(unitPrice)));
        return this;
    }

    public OrderBuilder Placed() => In(OrderStatus.AwaitingPayment);
    public OrderBuilder Paid() => In(OrderStatus.Paid);
    public OrderBuilder Shipped() => In(OrderStatus.Shipped);
    public OrderBuilder Cancelled() => In(OrderStatus.Cancelled);

    // TODO Lab 11: StartCheckout, add the lines (or one default line "ITEM-01" × 1 at 100.000 đ when none were given),
    //              then walk the REAL domain methods up to _status: Cancel | Place → ConfirmPayment(AmountDue) → Ship.
    public Order Build() => throw new NotImplementedException("TODO Lab 11");

    private OrderBuilder In(OrderStatus status)
    {
        _status = status;
        return this;
    }
}
