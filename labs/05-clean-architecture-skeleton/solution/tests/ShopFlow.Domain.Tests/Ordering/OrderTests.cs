using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Domain.Tests.Ordering;

// Pure unit tests: no database, no web server, no DI container — the payoff of a pure Domain layer.
public class OrderTests
{
    private static Order PlacedWithAirPods()
    {
        var order = Order.StartCheckout("an@example.com");
        order.AddLine("APP-PRO2", 1, 5_000_000m);
        order.Place();
        return order;
    }

    [Fact]
    public void Placing_an_order_makes_it_await_payment() =>
        PlacedWithAirPods().Status.ShouldBe(OrderStatus.AwaitingPayment);

    [Fact]
    public void A_customer_cannot_place_an_order_without_lines() =>
        Should.Throw<DomainException>(() => Order.StartCheckout("an@example.com").Place());

    [Fact]
    public void Receiving_the_full_amount_marks_the_order_as_paid()
    {
        var order = PlacedWithAirPods();
        order.ConfirmPayment(5_000_000m);
        order.Status.ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public void A_paid_order_cannot_be_cancelled_it_must_be_refunded()
    {
        var order = PlacedWithAirPods();
        order.ConfirmPayment(5_000_000m);
        Should.Throw<DomainException>(order.Cancel);
    }
}
