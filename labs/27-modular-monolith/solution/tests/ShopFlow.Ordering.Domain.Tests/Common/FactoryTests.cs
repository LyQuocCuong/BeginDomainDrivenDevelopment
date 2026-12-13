using System.Reflection;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Common;

public class FactoryTests
{
    public static TheoryData<Type> AggregateRoots() => new(typeof(Order), typeof(Cart), typeof(Customer));

    /// <summary>Aggregates are created only through intention-revealing factories, never `new` + setters.</summary>
    [Theory]
    [MemberData(nameof(AggregateRoots))]
    public void An_aggregate_has_no_public_constructor(Type aggregate) =>
        aggregate.GetConstructors(BindingFlags.Public | BindingFlags.Instance).ShouldBeEmpty();

    [Fact]
    public void Register_creates_a_new_customer_with_a_new_identity() =>
        Customer.Register("Nguyen An", new Email("an@example.com")).Id
            .ShouldNotBe(Customer.Register("Nguyen An", new Email("an@example.com")).Id);

    [Fact]
    public void Reconstitute_rebuilds_an_existing_customer_with_her_stored_identity()
    {
        var stored = CustomerId.New();

        var customer = Customer.Reconstitute(stored, "Tran Linh", new Email("linh@example.com"), MembershipTier.Gold);

        customer.Id.ShouldBe(stored);
        customer.Tier.ShouldBe(MembershipTier.Gold);
    }

    [Fact]
    public void The_builder_gives_a_valid_order_in_the_state_the_test_asks_for()
    {
        var order = OrderBuilder.AnOrder().WithLine("IP16-128", 1, 25_000_000m).Shipped().Build();

        order.Status.ShouldBe(OrderStatus.Shipped);
        order.TotalAmount.ShouldBe(Money.Vnd(25_000_000m));
    }

    [Fact]
    public void The_builder_only_states_what_matters_the_rest_has_sensible_defaults() =>
        OrderBuilder.AnOrder().Paid().Build().Lines.ShouldHaveSingleItem();

    [Fact]
    public void The_builder_cannot_build_what_the_domain_refuses() =>
        Should.Throw<InvalidOperationException>(() => OrderBuilder.AnOrder().WithLine("GIFT-CARD", 1, 0m).Placed().Build())
            .Message.ShouldContain("order.zero_total");
}
