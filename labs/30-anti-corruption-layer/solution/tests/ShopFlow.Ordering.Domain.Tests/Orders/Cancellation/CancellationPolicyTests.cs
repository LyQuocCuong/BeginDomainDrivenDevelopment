using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Cancellation;

/// <summary>Lab 26: what each policy says, and how the order and the policy share the work (double dispatch).</summary>
public class CancellationPolicyTests
{
    private static readonly DateTimeOffset PlacedAt = new(2026, 12, 10, 9, 0, 0, TimeSpan.FromHours(7));

    [Fact]
    public void The_event_says_who_cancelled_and_why()
    {
        var order = OrderBuilder.AnOrder().Placed().Build();
        order.PullDomainEvents();

        order.Cancel(new SupportCancellation("agent-07", "  Duplicate order  ")).ShouldSucceed();

        var cancelled = order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderCancelled>();
        cancelled.CancelledBy.ShouldBe(CancelledBy.Support);
        cancelled.Reason.ShouldBe("Duplicate order");
    }

    [Fact]
    public void A_customer_without_a_reason_gets_the_standard_one()
    {
        var order = OrderBuilder.AnOrder().Placed().Build();

        new CustomerCancellation(order.CustomerId).Reason.ShouldBe("Cancelled by the customer");
    }

    [Fact]
    public void Someone_elses_order_looks_exactly_like_an_order_that_does_not_exist() =>
        OrderBuilder.AnOrder().Placed().Build().Cancel(new CustomerCancellation(CustomerId.New()))
            .ShouldFailWith(OrderErrors.NotFound);

    [Fact]
    public void The_payment_window_starts_when_the_order_is_placed_and_is_kept_in_utc()
    {
        var order = OrderBuilder.AnOrder().PlacedAt(PlacedAt).Build();

        order.PlacedAt.ShouldBe(PlacedAt);
        order.PlacedAt!.Value.Offset.ShouldBe(TimeSpan.Zero);   // PostgreSQL timestamptz only takes UTC (Npgsql)
    }

    [Fact]
    public void The_overdue_refusal_says_until_when_the_customer_may_still_pay()
    {
        var order = OrderBuilder.AnOrder().PlacedAt(PlacedAt).Build();

        var refused = order.Cancel(new OverduePaymentCancellation(PlacedAt.AddHours(1)));

        refused.ShouldFailWith("order.not_overdue");
        refused.Error.Message.ShouldContain("2026-12-11 02:00 UTC");   // 09:00 +07:00 the day before, plus 24 hours
    }

    [Fact]
    public void The_order_checks_its_lifecycle_first_and_only_then_asks_the_policy()
    {
        var spy = new SpyPolicy();

        OrderBuilder.AnOrder().Paid().Build().Cancel(spy).ShouldFailWith(OrderErrors.AlreadyPaid);

        spy.AskedAbout.ShouldBeNull();   // a paid order is refused whoever asks — the policy is not even consulted
    }

    [Fact]
    public void The_order_hands_itself_to_the_policy()   // the second dispatch
    {
        var order = OrderBuilder.AnOrder().Placed().Build();
        var spy = new SpyPolicy();

        order.Cancel(spy).ShouldSucceed();

        spy.AskedAbout.ShouldBeSameAs(order);
    }

    private sealed class SpyPolicy : ICancellationPolicy
    {
        public Order? AskedAbout { get; private set; }

        public CancelledBy CancelledBy => CancelledBy.Support;

        public string Reason => "spy";

        public Result Allows(Order order)
        {
            AskedAbout = order;
            return Result.Success();
        }
    }
}
