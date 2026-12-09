namespace ShopFlow.Ordering.Tests;

// Test names read like sentences Linh, Ms Hoa or Mr Nam could have said in the SF-1002 meeting.
public class OrderTests
{
    private static Order DraftWithAirPods()
    {
        var order = Order.StartCheckout("an@example.com");
        order.AddLine("APP-PRO2", quantity: 1, unitPrice: 5_000_000m);
        return order;
    }

    private static Order PlacedWithAirPods()
    {
        var order = DraftWithAirPods();
        order.Place();
        return order;
    }

    [Fact]
    public void A_new_checkout_starts_as_a_draft()
    {
        Order.StartCheckout("an@example.com").Status.ShouldBe(OrderStatus.Draft);
    }

    [Fact]
    public void A_customer_cannot_place_an_order_without_lines()
    {
        var order = Order.StartCheckout("an@example.com");

        Should.Throw<OrderingRuleViolation>(order.Place)
            .Message.ShouldBe("An order needs at least one line to be placed.");
    }

    [Fact]
    public void Placing_an_order_makes_it_await_payment()
    {
        PlacedWithAirPods().Status.ShouldBe(OrderStatus.AwaitingPayment);
    }

    [Fact]
    public void Lines_cannot_be_added_after_the_order_is_placed()
    {
        var order = PlacedWithAirPods();

        Should.Throw<OrderingRuleViolation>(() => order.AddLine("CBL-USBC", 1, 200_000m));
    }

    [Fact]
    public void Receiving_the_full_amount_marks_the_order_as_paid()
    {
        var order = PlacedWithAirPods();

        order.ConfirmPayment(5_000_000m);

        order.Status.ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public void A_partial_payment_does_not_mark_the_order_as_paid()
    {
        var order = PlacedWithAirPods();

        Should.Throw<OrderingRuleViolation>(() => order.ConfirmPayment(4_000_000m));
        order.Status.ShouldBe(OrderStatus.AwaitingPayment);
    }

    [Fact]
    public void The_warehouse_may_pick_a_paid_order_but_not_one_awaiting_payment()
    {
        var awaiting = PlacedWithAirPods();
        var paid = PlacedWithAirPods();
        paid.ConfirmPayment(5_000_000m);

        awaiting.IsReadyForFulfillment.ShouldBeFalse();
        paid.IsReadyForFulfillment.ShouldBeTrue();
    }

    [Fact]
    public void A_customer_can_cancel_an_order_that_is_not_paid_yet()
    {
        var order = PlacedWithAirPods();

        order.Cancel();

        order.Status.ShouldBe(OrderStatus.Cancelled);
    }

    [Fact]
    public void A_paid_order_cannot_be_cancelled_it_must_be_refunded()
    {
        var order = PlacedWithAirPods();
        order.ConfirmPayment(5_000_000m);

        Should.Throw<OrderingRuleViolation>(order.Cancel).Message.ShouldContain("refunded");
    }
}
