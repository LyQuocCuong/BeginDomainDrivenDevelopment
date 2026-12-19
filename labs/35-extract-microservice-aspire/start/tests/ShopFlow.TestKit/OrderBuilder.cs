using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;
using ShopFlow.SharedKernel;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.TestKit;

/// <summary>
/// Test Data Builder: tests say only what matters to them ("a paid order with an iPhone") and get a valid order.
/// It drives the REAL domain methods (AddLine, Place, ConfirmPayment, Ship…), so it can never build an order the
/// domain itself would refuse. Lab 20 moved it to ShopFlow.TestKit so every test project builds orders the same way.
/// </summary>
public sealed class OrderBuilder
{
    private CustomerId _customerId = CustomerId.New();
    private Email _email = new("an@example.com");
    private readonly List<(Sku Sku, Quantity Quantity, Money UnitPrice)> _lines = [];
    private OrderStatus _status = OrderStatus.Draft;
    private DateTimeOffset? _placedAt;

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

    /// <summary>Lab 26: placed at a given time (the start of the payment window).</summary>
    public OrderBuilder PlacedAt(DateTimeOffset placedAt)
    {
        _placedAt = placedAt;
        return _status == OrderStatus.Draft ? Placed() : this;
    }
    public OrderBuilder Paid() => In(OrderStatus.Paid);
    public OrderBuilder Packed() => In(OrderStatus.Packed);
    public OrderBuilder Shipped() => In(OrderStatus.Shipped);
    public OrderBuilder Delivered() => In(OrderStatus.Delivered);
    public OrderBuilder ReturnRequested() => In(OrderStatus.ReturnRequested);
    public OrderBuilder Returned() => In(OrderStatus.Returned);
    public OrderBuilder Cancelled() => In(OrderStatus.Cancelled);
    public OrderBuilder Refunded() => In(OrderStatus.Refunded);

    /// <summary>
    /// Lab 21: the happy path through the lifecycle, step by step. To reach a status the builder replays the steps
    /// before it — every one through a REAL method, so it can only reach statuses the domain allows.
    /// </summary>
    private (OrderStatus Reached, Func<Order, Result> Step)[] HappyPath =>
    [
        (OrderStatus.AwaitingPayment, o => o.Place(_placedAt)),
        (OrderStatus.Paid, o => o.ConfirmPayment(o.AmountDue)),
        (OrderStatus.Packed, o => o.Pack()),
        (OrderStatus.Shipped, o => o.Ship()),
        (OrderStatus.Delivered, o => o.Deliver()),
        (OrderStatus.ReturnRequested, o => o.RequestReturn("Does not fit")),
        (OrderStatus.Returned, o => o.ReceiveReturn()),
    ];

    public Order Build()
    {
        var order = Order.StartCheckout(_customerId, _email);
        var lines = _lines.Count > 0 ? _lines : [(new Sku("ITEM-01"), new Quantity(1), Money.Vnd(100_000m))];
        foreach (var (sku, quantity, price) in lines)
            Must(order.AddLine(sku, quantity, price));

        switch (_status)
        {
            case OrderStatus.Draft:
                return order;
            case OrderStatus.Cancelled:
                Must(order.Cancel(new CustomerCancellation(order.CustomerId)));
                return order;
            case OrderStatus.Refunded:
                // Everything that was paid is given back — through the real Refund method, like every other step.
                Must(order.Place(_placedAt));
                Must(order.ConfirmPayment(order.AmountDue));
                Must(order.Refund(order.RefundableAmount, "Test refund"));
                return order;
        }

        foreach (var (reached, step) in HappyPath)
        {
            Must(step(order));
            if (reached == _status) return order;
        }
        throw new InvalidOperationException($"OrderBuilder: no path to {_status}.");
    }

    /// <summary>The builder cannot build what the domain refuses: a refused step is a broken test setup.</summary>
    private static void Must(Result result)
    {
        if (result.IsFailure)
            throw new InvalidOperationException($"OrderBuilder: the domain refused ({result.Error.Code}) {result.Error.Message}");
    }

    private OrderBuilder In(OrderStatus status)
    {
        _status = status;
        return this;
    }
}
