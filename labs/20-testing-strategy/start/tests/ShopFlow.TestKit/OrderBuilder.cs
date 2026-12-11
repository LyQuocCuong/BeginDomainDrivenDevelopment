using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;
using ShopFlow.Domain.Common;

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
    public OrderBuilder Refunded() => In(OrderStatus.Refunded);

    public Order Build()
    {
        var order = Order.StartCheckout(_customerId, _email);
        var lines = _lines.Count > 0 ? _lines : [(new Sku("ITEM-01"), new Quantity(1), Money.Vnd(100_000m))];
        foreach (var (sku, quantity, price) in lines)
            Must(order.AddLine(sku, quantity, price));

        if (_status == OrderStatus.Draft) return order;
        if (_status == OrderStatus.Cancelled)
        {
            Must(order.Cancel());
            return order;
        }

        Must(order.Place());
        if (_status == OrderStatus.AwaitingPayment) return order;
        Must(order.ConfirmPayment(order.AmountDue));
        if (_status == OrderStatus.Paid) return order;
        if (_status == OrderStatus.Refunded)
        {
            // TODO Lab 20: give back everything that was paid — through the REAL domain method, like every other step:
            //   Must(order.Refund(order.RefundableAmount, "Test refund")); return order;
            throw new NotImplementedException("TODO Lab 20: OrderBuilder.Refunded()");
        }
        Must(order.Ship());
        return order;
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
