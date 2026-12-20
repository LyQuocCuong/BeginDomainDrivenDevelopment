using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Shipping;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Shipping;

/// <summary>Lab 22 — the strategy plugged into the domain service: the carrier prices the DISCOUNTED subtotal.</summary>
public class ShippingPricingTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);
    private static readonly PricingService Pricing = new();

    private static Order OrderOf(decimal unitPrice)
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(new Sku("ITEM-01"), new Quantity(1), Money.Vnd(unitPrice));
        return order;
    }

    [Fact]
    public void Without_a_choice_the_order_ships_economy_in_the_city() =>
        Pricing.Quote(OrderOf(300_000m), CustomerMother.Linh(MembershipTier.Regular), null, Today).ShouldSucceed()
            .ShippingFee.ShouldBe(Money.Vnd(30_000m));

    [Fact]
    public void Express_is_half_price_for_a_gold_member()
    {
        var quote = Pricing.Quote(OrderOf(1_000_000m), CustomerMother.Linh(MembershipTier.Gold), null, Today,
            new Delivery(new FastLaneShipping(), ShippingZone.Remote)).ShouldSucceed();

        quote.Discount.ShouldBe(Money.Vnd(50_000m));
        quote.ShippingFee.ShouldBe(Money.Vnd(45_000m));
        quote.Total.ShouldBe(Money.Vnd(995_000m));
    }

    [Fact]
    public void A_platinum_member_never_pays_economy_shipping() =>
        Pricing.Quote(OrderOf(100_000m), CustomerMother.Linh(MembershipTier.FromName("Platinum")), null, Today).ShouldSucceed()
            .ShippingFee.ShouldBe(Money.Vnd(0m));

    [Fact]
    public void An_order_cannot_be_placed_with_a_carrier_that_does_not_serve_the_zone()
    {
        var order = OrderOf(300_000m);

        order.Place(Pricing, CustomerMother.Linh(MembershipTier.Regular), null, Today.ToDateTime(new TimeOnly(9, 0)), new Delivery(new CityNowShipping(), ShippingZone.Remote))
            .ShouldFailWith("shipping.zone_not_served");
        order.Status.ShouldBe(OrderStatus.Draft);
    }
}
