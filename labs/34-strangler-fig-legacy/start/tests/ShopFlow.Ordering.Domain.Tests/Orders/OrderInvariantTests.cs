using System.Reflection;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

/// <summary>Every invariant of the Order aggregate, written as a business sentence.</summary>
public class OrderInvariantTests
{
    private static readonly Sku IPhone = new("IP16-128");
    private static readonly Sku AirPods = new("APP-PRO2");
    private static readonly Money IPhonePrice = Money.Vnd(25_000_000m);
    private static readonly Money AirPodsPrice = Money.Vnd(5_000_000m);

    private static Order Draft()
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(IPhone, new Quantity(1), IPhonePrice);
        order.AddLine(AirPods, new Quantity(2), AirPodsPrice);
        return order;
    }

    private static Order Shipped()
    {
        var order = Draft();
        order.Place();
        order.ConfirmPayment(order.TotalAmount);
        order.Pack();
        order.Ship();
        return order;
    }

    // ---- SF-1104: a shipped (or placed) order cannot be edited ----

    [Fact]
    public void A_shipped_order_cannot_get_new_lines() =>
        Shipped().AddLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(1m)).ShouldFailWith("order.lines_locked");

    [Fact]
    public void A_shipped_order_cannot_lose_lines() =>
        Shipped().RemoveLine(IPhone).ShouldFailWith("order.lines_locked");

    [Fact]
    public void A_placed_order_cannot_change_quantities()
    {
        var order = Draft();
        order.Place();

        order.ChangeQuantity(IPhone, new Quantity(5)).ShouldFailWith("order.lines_locked");
        order.TotalAmount.ShouldBe(Money.Vnd(35_000_000m));
    }

    // ---- Lines ----

    [Fact]
    public void Changing_a_quantity_updates_the_total()
    {
        var order = Draft();

        order.ChangeQuantity(AirPods, new Quantity(1));

        order.TotalAmount.ShouldBe(Money.Vnd(30_000_000m));
    }

    [Fact]
    public void Removing_a_line_updates_the_total()
    {
        var order = Draft();

        order.RemoveLine(AirPods);

        order.Lines.ShouldHaveSingleItem().Sku.ShouldBe(IPhone);
        order.TotalAmount.ShouldBe(IPhonePrice);
    }

    [Fact]
    public void Removing_a_sku_that_is_not_in_the_order_is_rejected() =>
        Draft().RemoveLine(new Sku("CASE-01")).ShouldFailWith("order.line_not_found");

    [Fact]
    public void The_same_sku_at_a_different_price_is_rejected() =>
        Draft().AddLine(IPhone, new Quantity(1), Money.Vnd(24_000_000m)).ShouldFailWith("order.sku_different_price");

    [Fact]
    public void An_order_has_at_most_20_lines_and_a_rejected_line_changes_nothing()
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        for (var i = 1; i <= Order.MaxLines; i++)
            order.AddLine(new Sku($"SKU-{i:00}"), new Quantity(1), Money.Vnd(1_000m));

        order.AddLine(new Sku("SKU-21"), new Quantity(1), Money.Vnd(1_000m)).ShouldFailWith(OrderErrors.TooManyLines);
        order.Lines.Count.ShouldBe(Order.MaxLines);
    }

    [Fact]
    public void Topping_up_an_existing_sku_does_not_count_as_a_new_line()
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        for (var i = 1; i <= Order.MaxLines; i++)
            order.AddLine(new Sku($"SKU-{i:00}"), new Quantity(1), Money.Vnd(1_000m));

        order.AddLine(new Sku("SKU-01"), new Quantity(1), Money.Vnd(1_000m));

        order.Lines.Count.ShouldBe(Order.MaxLines);
    }

    // ---- Placing ----

    [Fact]
    public void An_order_whose_total_is_zero_cannot_be_placed()
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(new Sku("GIFT-CARD"), new Quantity(1), Money.Vnd(0m));

        order.Place().ShouldFailWith(OrderErrors.ZeroTotal);
        order.Status.ShouldBe(OrderStatus.Draft);
    }

    [Fact]
    public void An_order_cannot_be_placed_twice()
    {
        var order = Draft();
        order.Place();

        order.Place().ShouldFailWith("order.lines_locked");
    }

    // ---- Status flow ----

    [Fact]
    public void Only_a_packed_order_can_be_shipped()   // Lab 21: was "only a paid order"; the warehouse packs first
    {
        var order = Draft();
        order.Place();

        order.Ship().ShouldFailWith(OrderErrors.NotPacked);
        order.ConfirmPayment(order.TotalAmount);
        order.Ship().ShouldFailWith(OrderErrors.NotPacked);
        order.Pack().ShouldSucceed();
        order.Ship().ShouldSucceed();
        order.Status.ShouldBe(OrderStatus.Shipped);
    }

    [Fact]
    public void A_shipped_order_cannot_be_cancelled() =>
        Shipped().CancelByCustomer().ShouldFailWith(OrderErrors.AlreadyPaid);

    [Fact]
    public void An_unpaid_order_can_be_cancelled()
    {
        var order = Draft();
        order.Place();

        order.CancelByCustomer();

        order.Status.ShouldBe(OrderStatus.Cancelled);
    }

    // ---- Encapsulation: the boundary cannot be bypassed ----

    [Fact]
    public void Lines_cannot_be_added_from_outside_the_aggregate()
    {
        var order = Shipped();
        var lines = (ICollection<OrderLine>)order.Lines;   // what a "clever" caller would try

        lines.IsReadOnly.ShouldBeTrue();
        Should.Throw<NotSupportedException>(() => lines.Add(new OrderLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(1m))));
    }

    [Fact]
    public void The_lines_cannot_be_cast_back_to_a_list() =>
        (Draft().Lines as List<OrderLine>).ShouldBeNull();

    [Fact]
    public void Order_state_can_only_change_through_its_methods()
    {
        var publicSetters = typeof(Order).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.SetMethod is { IsPublic: true })
            .Select(p => p.Name);

        publicSetters.ShouldBeEmpty();
    }
}
