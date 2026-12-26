using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Promotions;

/// <summary>
/// Ticket SF-2301 as a DECISION TABLE: "subtotal over 500k AND (VIP member OR first-time buyer)".
/// Each row was agreed with Mai (Marketing) — the edge cases (exactly 500k, Silver, a returning Regular) included.
/// </summary>
public class WelcomeVipPromotionTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);
    private static readonly PricingService Pricing = new();

    [Theory]
    [InlineData(1_000_000, "Regular", 0, true)]    // first-time buyer
    [InlineData(1_000_000, "Regular", 1, false)]   // returning, not VIP
    [InlineData(1_000_000, "Silver", 2, false)]    // Silver is not VIP
    [InlineData(1_000_000, "Gold", 3, true)]       // VIP, returning
    [InlineData(1_000_000, "Platinum", 5, true)]   // VIP
    [InlineData(500_000, "Gold", 0, false)]        // exactly 500k is NOT "over 500k"
    [InlineData(500_001, "Silver", 0, true)]       // just over, first-time buyer
    [InlineData(300_000, "Regular", 0, false)]     // too small
    public void The_decision_table_of_the_ticket(decimal subtotal, string tier, int paidOrders, bool eligible)
    {
        var customer = Customer(tier, paidOrders);

        PromotionCatalog.WelcomeVip.AppliesTo(new PromotionCandidate(customer, Money.Vnd(subtotal))).ShouldBe(eligible);
    }

    [Fact]
    public void The_rule_reads_like_the_ticket()
    {
        PromotionCatalog.WelcomeVip.Eligibility.Description
            .ShouldBe("(subtotal over 500,000 VND AND (VIP member OR first-time buyer))");
        PromotionCatalog.WelcomeVip.Audience.Description.ShouldBe("(VIP member OR first-time buyer)");
    }

    [Fact]
    public void An_eligible_customer_gets_the_promotion_on_top_of_her_member_discount()   // Lab 24: stacking
    {
        var quote = Pricing.Quote(OrderOf(1_000_000m), Customer("Gold", 3), null, Today, promotions: PromotionCatalog.Running)
            .ShouldSucceed();

        quote.Discount.ShouldBe(Money.Vnd(145_000m));   // 5% of 1.000.000, then 10% of the 950.000 left
        quote.DiscountReason.ShouldBe("Gold member 5% + Promotion WELCOME-VIP");
    }

    [Fact]
    public void A_coupon_stacks_after_the_promotion()
    {
        var coupon = new Coupon("BIG20", 20m, Money.Vnd(0m), Today);

        var quote = Pricing.Quote(OrderOf(1_000_000m), Customer("Regular", 0), [coupon], Today, promotions: PromotionCatalog.Running)
            .ShouldSucceed();

        quote.Discount.ShouldBe(Money.Vnd(280_000m));   // 100.000, then 20% of 900.000
        quote.DiscountReason.ShouldBe("Promotion WELCOME-VIP + Coupon BIG20");
    }

    [Fact]
    public void A_customer_outside_the_audience_keeps_her_member_discount()
    {
        var quote = Pricing.Quote(OrderOf(1_000_000m), Customer("Silver", 2), null, Today, promotions: PromotionCatalog.Running)
            .ShouldSucceed();

        quote.DiscountReason.ShouldBe("Silver member 3%");
    }

    [Fact]
    public void Without_running_promotions_pricing_is_unchanged() =>
        Pricing.Quote(OrderOf(1_000_000m), Customer("Regular", 0), null, Today).ShouldSucceed()
            .Discount.ShouldBe(Money.Vnd(0m));

    [Fact]
    public void The_seed_campaign_is_a_new_instance_each_time()
    {
        // Lab 36: a promotion is a mutable aggregate now — pausing "the" static WELCOME-VIP in one test would pause it for all.
        PromotionCatalog.WelcomeVip.ShouldNotBeSameAs(PromotionCatalog.WelcomeVip);
        PromotionCatalog.WelcomeVip.Id.ShouldBe(PromotionCatalog.WelcomeVipId);
    }

    private static Customer Customer(string tier, int paidOrders)
    {
        var customer = CustomerMother.Linh(MembershipTier.FromName(tier));
        for (var i = 0; i < paidOrders; i++) customer.RecordPaidOrder();
        return customer;
    }

    private static Order OrderOf(decimal amount)
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("linh@example.com"));
        order.AddLine(new Sku("APP-PRO2"), new Quantity(1), Money.Vnd(amount)).ShouldSucceed();
        return order;
    }
}
