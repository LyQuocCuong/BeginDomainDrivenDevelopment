using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Domain.Tests;

/// <summary>Lab 20: the toolkit is code too — if a builder lies, every test that uses it lies.</summary>
public class TestKitTests
{
    public static TheoryData<string, OrderStatus> Statuses => new()
    {
        { "draft", OrderStatus.Draft },
        { "placed", OrderStatus.AwaitingPayment },
        { "paid", OrderStatus.Paid },
        { "packed", OrderStatus.Packed },
        { "shipped", OrderStatus.Shipped },
        { "delivered", OrderStatus.Delivered },
        { "return requested", OrderStatus.ReturnRequested },
        { "returned", OrderStatus.Returned },
        { "cancelled", OrderStatus.Cancelled },
        { "refunded", OrderStatus.Refunded },
    };

    [Theory]
    [MemberData(nameof(Statuses))]
    public void The_order_builder_reaches_every_status_through_real_domain_methods(string name, OrderStatus expected)
    {
        var builder = OrderBuilder.AnOrder();
        var order = name switch
        {
            "draft" => builder.Build(),
            "placed" => builder.Placed().Build(),
            "paid" => builder.Paid().Build(),
            "packed" => builder.Packed().Build(),
            "shipped" => builder.Shipped().Build(),
            "delivered" => builder.Delivered().Build(),
            "return requested" => builder.ReturnRequested().Build(),
            "returned" => builder.Returned().Build(),
            "cancelled" => builder.Cancelled().Build(),
            _ => builder.Refunded().Build(),
        };

        order.Status.ShouldBe(expected);
    }

    [Fact]
    public void A_refunded_order_gave_back_everything_that_was_paid()
    {
        var order = OrderBuilder.AnOrder().WithLine("APP-PRO2", 2, 4_500_000m).Refunded().Build();

        order.RefundableAmount.Amount.ShouldBe(0m);
        order.RefundedAmount.ShouldBe(order.AmountDue);
        order.DomainEvents.OfType<OrderRefunded>().ShouldHaveSingleItem();
    }

    [Fact]
    public void The_customer_mother_gives_well_known_customers()
    {
        var linh = CustomerMother.Linh(MembershipTier.Gold);

        linh.Name.ShouldBe("Tran Linh");
        linh.Tier.ShouldBe(MembershipTier.Gold);
        CustomerMother.An().Email.Value.ShouldBe("an@example.com");
    }

    [Fact]
    public void Customers_for_a_real_database_never_share_an_email()
    {
        CustomerMother.Unique().Email.ShouldNotBe(CustomerMother.Unique().Email);
    }
}
