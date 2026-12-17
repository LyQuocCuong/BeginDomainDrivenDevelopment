using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders;

public class PricingServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly PricingService Pricing = new();
    private static readonly Coupon Welcome10 = new("WELCOME10", 10m, Money.Vnd(200_000m), new DateOnly(2027, 12, 31));

    private static Order OrderOf(decimal unitPrice, int quantity = 1)
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(new Sku("ITEM-01"), new Quantity(quantity), Money.Vnd(unitPrice));
        return order;
    }

    [Fact]
    public void A_regular_customer_pays_the_subtotal_plus_shipping_under_500k()
    {
        var quote = Pricing.Quote(OrderOf(300_000m), CustomerMother.Linh(MembershipTier.Regular), null, Today).ShouldSucceed();

        quote.Discount.ShouldBe(Money.Vnd(0m));
        quote.ShippingFee.ShouldBe(Money.Vnd(30_000m));
        quote.Total.ShouldBe(Money.Vnd(330_000m));
    }

    [Fact]
    public void Shipping_is_free_from_500k() =>
        Pricing.Quote(OrderOf(500_000m), CustomerMother.Linh(MembershipTier.Regular), null, Today).ShouldSucceed().ShippingFee.ShouldBe(Money.Vnd(0m));

    [Fact]
    public void Free_shipping_is_judged_after_the_discount()
    {
        // 520.000 - 5% (26.000) = 494.000 < 500.000 → shipping is charged
        var quote = Pricing.Quote(OrderOf(520_000m), CustomerMother.Linh(MembershipTier.Gold), null, Today).ShouldSucceed();

        quote.Discount.ShouldBe(Money.Vnd(26_000m));
        quote.ShippingFee.ShouldBe(Money.Vnd(30_000m));
    }

    [Theory]
    [InlineData("Regular", 0)]
    [InlineData("Silver", 30_000)]
    [InlineData("Gold", 50_000)]
    [InlineData("Platinum", 80_000)]
    public void Members_get_a_discount_by_tier(string tier, decimal expected) =>   // attributes need constants → the name
        Pricing.Quote(OrderOf(1_000_000m), CustomerMother.Linh(MembershipTier.FromName(tier)), null, Today).ShouldSucceed()
            .Discount.ShouldBe(Money.Vnd(expected));

    [Fact]
    public void Discounts_stack_each_percentage_on_what_is_left()   // Lab 24 (until Lab 23: the better one only)
    {
        var quote = Pricing.Quote(OrderOf(1_000_000m), CustomerMother.Linh(MembershipTier.Gold), [Welcome10], Today).ShouldSucceed();

        quote.Discount.ShouldBe(Money.Vnd(145_000m));       // 50.000 (5%) + 95.000 (10% of 950.000) — not 150.000
        quote.DiscountReason.ShouldBe("Gold member 5% + Coupon WELCOME10");
    }

    [Fact]
    public void A_small_coupon_now_adds_to_the_member_discount()
    {
        var small = new Coupon("SMALL3", 3m, Money.Vnd(0m), new DateOnly(2027, 1, 1));

        var quote = Pricing.Quote(OrderOf(1_000_000m), CustomerMother.Linh(MembershipTier.Gold), [small], Today).ShouldSucceed();

        quote.Discount.ShouldBe(Money.Vnd(78_500m));        // 50.000 + 3% of 950.000
        quote.DiscountReason.ShouldBe("Gold member 5% + Coupon SMALL3");
    }

    [Fact]
    public void An_expired_coupon_is_rejected()
    {
        var expired = new Coupon("BLACKFRIDAY", 20m, Money.Vnd(0m), new DateOnly(2026, 11, 30));

        Pricing.Quote(OrderOf(1_000_000m), CustomerMother.Linh(MembershipTier.Regular), [expired], Today).ShouldFailWith("coupon.expired");
    }

    [Fact]
    public void A_coupon_is_valid_on_its_last_day() =>
        Pricing.Quote(OrderOf(1_000_000m), CustomerMother.Linh(MembershipTier.Regular), [Welcome10], new DateOnly(2027, 12, 31))
            .ShouldSucceed().Discount.ShouldBe(Money.Vnd(100_000m));

    [Fact]
    public void A_coupon_needs_its_minimum_subtotal() =>
        Pricing.Quote(OrderOf(150_000m), CustomerMother.Linh(MembershipTier.Regular), [Welcome10], Today).ShouldFailWith("coupon.minimum_not_reached");
}
