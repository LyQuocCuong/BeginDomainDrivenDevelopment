using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

public class OrderEventTests
{
    [Fact]
    public void Placing_an_order_records_OrderPlaced_with_the_amount_due()
    {
        var order = OrderBuilder.AnOrder().WithLine("APP-PRO2", 1, 5_000_000m).Build();

        order.Place();

        var placed = order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderPlaced>();
        placed.OrderId.ShouldBe(order.Id);
        placed.CustomerId.ShouldBe(order.CustomerId);
        placed.AmountDue.ShouldBe(Money.Vnd(5_000_000m));
    }

    [Fact]
    public void A_rejected_command_records_no_event()
    {
        var order = OrderBuilder.AnOrder().WithLine("GIFT-CARD", 1, 0m).Build();

        order.Place().ShouldFailWith(OrderErrors.ZeroTotal);

        order.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void The_life_of_an_order_is_told_by_its_events()
    {
        var order = OrderBuilder.AnOrder().Build();

        order.Place();
        order.ConfirmPayment(order.AmountDue);
        order.Pack();
        order.Ship();
        order.Deliver();

        order.DomainEvents.Select(e => e.GetType().Name)
            .ShouldBe(["OrderPlaced", "OrderPaid", "OrderPacked", "OrderShipped", "OrderDelivered"]);
    }

    [Fact]
    public void Cancelling_records_OrderCancelled() =>
        OrderBuilder.AnOrder().Cancelled().Build().DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderCancelled>();

    [Fact]
    public void Pulling_the_events_hands_them_over_once()
    {
        var order = OrderBuilder.AnOrder().Placed().Build();

        order.PullDomainEvents().Count.ShouldBe(1);
        order.PullDomainEvents().ShouldBeEmpty();
        order.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Registering_a_customer_records_CustomerRegistered_but_reconstituting_one_does_not()
    {
        Customer.Register("Nguyen An", new Email("an@example.com")).DomainEvents
            .ShouldHaveSingleItem().ShouldBeOfType<CustomerRegistered>();

        Customer.Reconstitute(CustomerId.New(), "Nguyen An", new Email("an@example.com")).DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void A_paid_order_makes_her_a_returning_buyer()
    {
        var customer = Customer.Reconstitute(CustomerId.New(), "Nguyen An", new Email("an@example.com"));

        customer.RecordPaidOrder();

        customer.PaidOrders.ShouldBe(1);   // Lab 36: points are earned in the Loyalty context
    }
}
