using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

/// <summary>Lab 18: the refund invariant, inside ONE instance. (Across two requests: see the PostgreSQL tests.)</summary>
public class OrderRefundTests
{
    // 4.500.000 đ due: one line at 4.500.000 đ, free shipping above 500.000 đ.
    private static Order PaidOrder() => OrderBuilder.AnOrder().WithLine("APP-PRO2", 1, 4_500_000m).Paid().Build();

    [Fact]
    public void A_partial_refund_keeps_the_order_paid_and_records_OrderRefunded()
    {
        var order = PaidOrder();
        order.PullDomainEvents();

        order.Refund(Money.Vnd(1_000_000m), "scratched box").ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.Paid);
        order.RefundedAmount.ShouldBe(Money.Vnd(1_000_000m));
        order.RefundableAmount.ShouldBe(Money.Vnd(3_500_000m));
        order.DomainEvents.ShouldHaveSingleItem().ShouldBe(new OrderRefunded(order.Id, order.CustomerId, Money.Vnd(1_000_000m), "scratched box"));
    }

    [Fact]
    public void Refunding_everything_makes_the_order_Refunded()
    {
        var order = PaidOrder();

        order.Refund(Money.Vnd(1_500_000m), "part 1").ShouldSucceed();
        order.Refund(Money.Vnd(3_000_000m), "part 2").ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.Refunded);
        order.RefundableAmount.ShouldBe(Money.Vnd(0m));
    }

    [Fact]
    public void A_refund_can_never_exceed_what_is_left()
    {
        var order = PaidOrder();
        order.Refund(Money.Vnd(3_000_000m), "first").ShouldSucceed();

        order.Refund(Money.Vnd(3_000_000m), "second").ShouldFailWith("order.refund_exceeds_paid");

        order.RefundedAmount.ShouldBe(Money.Vnd(3_000_000m));
    }

    [Fact]
    public void Only_a_paid_or_shipped_order_can_be_refunded()
    {
        OrderBuilder.AnOrder().Placed().Build().Refund(Money.Vnd(1m), "x").ShouldFailWith("order.not_refundable");
        OrderBuilder.AnOrder().Cancelled().Build().Refund(Money.Vnd(1m), "x").ShouldFailWith("order.not_refundable");
        OrderBuilder.AnOrder().Shipped().Build().Refund(Money.Vnd(1m), "x").ShouldSucceed();
    }

    [Fact]
    public void A_zero_refund_is_refused() =>
        PaidOrder().Refund(Money.Vnd(0m), "x").ShouldFailWith(OrderErrors.RefundNotPositive);

    [Fact]
    public void A_refunded_order_cannot_be_cancelled()
    {
        var order = PaidOrder();
        order.Refund(order.AmountDue, "all").ShouldSucceed();

        order.CancelByCustomer().ShouldFailWith(OrderErrors.AlreadyPaid);
    }
}
