using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

// Pure unit tests: no database, no web server, no DI container — the payoff of a pure Domain layer.
public class OrderTests
{
    private static readonly Email An = new("an@example.com");
    private static readonly Sku AirPods = new("APP-PRO2");

    private static Order PlacedWithAirPods()
    {
        var order = Order.StartCheckout(CustomerId.New(), An);
        order.AddLine(AirPods, new Quantity(1), Money.Vnd(5_000_000m));
        order.Place();
        return order;
    }

    [Fact]
    public void Placing_an_order_makes_it_await_payment() =>
        PlacedWithAirPods().Status.ShouldBe(OrderStatus.AwaitingPayment);

    [Fact]
    public void A_customer_cannot_place_an_order_without_lines() =>
        Order.StartCheckout(CustomerId.New(), An).Place().ShouldFailWith(OrderErrors.Empty);

    [Fact]
    public void Receiving_the_full_amount_marks_the_order_as_paid()
    {
        var order = PlacedWithAirPods();
        order.ConfirmPayment(Money.Vnd(5_000_000m));
        order.Status.ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public void A_paid_order_cannot_be_cancelled_it_must_be_refunded()
    {
        var order = PlacedWithAirPods();
        order.ConfirmPayment(Money.Vnd(5_000_000m));
        order.CancelByCustomer().ShouldFailWith(OrderErrors.AlreadyPaid);
    }

    [Fact]
    public void Adding_the_same_sku_twice_increases_the_quantity_of_one_line()
    {
        var order = Order.StartCheckout(CustomerId.New(), An);
        order.AddLine(new Sku("ip16-128"), new Quantity(1), Money.Vnd(25_000_000m));
        order.AddLine(new Sku("IP16-128"), new Quantity(2), Money.Vnd(25_000_000m));

        order.Lines.ShouldHaveSingleItem().Quantity.ShouldBe(new Quantity(3));
        order.TotalAmount.ShouldBe(Money.Vnd(75_000_000m));
    }

    [Fact]
    public void An_order_in_dong_rejects_a_price_in_dollars()
    {
        var order = Order.StartCheckout(CustomerId.New(), An);

        order.AddLine(AirPods, new Quantity(1), new Money(199m, Currency.Usd)).ShouldFailWith("order.currency_mismatch");
    }

    [Fact]
    public void Paying_in_another_currency_is_rejected_not_silently_compared()
    {
        var order = PlacedWithAirPods();

        order.ConfirmPayment(new Money(5_000_000m, Currency.Usd)).ShouldFailWith("order.amount_mismatch");
        order.Status.ShouldBe(OrderStatus.AwaitingPayment);
    }
}
