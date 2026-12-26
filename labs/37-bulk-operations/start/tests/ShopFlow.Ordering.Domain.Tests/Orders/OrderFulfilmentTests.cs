using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

/// <summary>Lab 21 (SF-1701): packing, delivery and returns — the behaviour around the new transitions.</summary>
public class OrderFulfilmentTests
{
    private static Order Delivered() => OrderBuilder.AnOrder().WithLine("APP-PRO2", 1, 4_500_000m).Delivered().Build();

    [Fact]
    public void A_paid_order_is_packed_shipped_and_delivered()
    {
        var order = OrderBuilder.AnOrder().Paid().Build();

        order.Pack().ShouldSucceed();
        order.Ship().ShouldSucceed();
        order.Deliver().ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.Delivered);
    }

    [Fact]
    public void Steps_cannot_be_skipped()
    {
        OrderBuilder.AnOrder().Placed().Build().Pack().ShouldFailWith(OrderErrors.NotPaid);
        OrderBuilder.AnOrder().Paid().Build().Ship().ShouldFailWith(OrderErrors.NotPacked);
        OrderBuilder.AnOrder().Packed().Build().Deliver().ShouldFailWith(OrderErrors.NotShipped);
        OrderBuilder.AnOrder().Shipped().Build().RequestReturn("Too big").ShouldFailWith(OrderErrors.NotDelivered);
    }

    [Fact]
    public void A_returned_order_is_refunded_in_full()
    {
        var order = Delivered();

        order.RequestReturn("Does not fit").ShouldSucceed();
        order.Refund(Money.Vnd(1m), "too early").ShouldFailWith("order.not_refundable");   // goods not back yet
        order.ReceiveReturn().ShouldSucceed();
        order.RefundableAmount.ShouldBe(order.AmountDue);
        order.Refund(order.RefundableAmount, "Returned").ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.Refunded);
    }

    [Fact]
    public void A_rejected_return_leaves_the_order_delivered()
    {
        var order = Delivered();
        order.RequestReturn("Changed my mind");

        order.RejectReturn("Outside the 7-day window").ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.Delivered);
        order.DomainEvents.OfType<OrderReturnRejected>().ShouldHaveSingleItem().Reason.ShouldBe("Outside the 7-day window");
    }

    [Fact]
    public void A_return_needs_a_reason() =>
        Delivered().RequestReturn(" ").ShouldFailWith(OrderErrors.ReasonRequired);

    [Fact]
    public void A_delivered_order_is_refunded_only_through_a_return() =>
        Delivered().Refund(Money.Vnd(1m), "goodwill").ShouldFailWith("order.not_refundable");

    [Fact]
    public void A_packed_order_can_still_be_refunded_but_not_cancelled()
    {
        var order = OrderBuilder.AnOrder().Packed().Build();

        order.CancelByCustomer().ShouldFailWith(OrderErrors.AlreadyPaid);
        order.Refund(order.RefundableAmount, "Out of stock after all").ShouldSucceed();
        order.Status.ShouldBe(OrderStatus.Refunded);
    }

    [Fact]
    public void Every_step_is_told_by_an_event()
    {
        var order = Delivered();
        order.RequestReturn("Broken screen");
        order.ReceiveReturn();

        order.DomainEvents.Select(e => e.GetType().Name).ShouldBe(
            ["OrderPlaced", "OrderPaid", "OrderPacked", "OrderShipped", "OrderDelivered", "OrderReturnRequested", "OrderReturned"]);
    }
}
