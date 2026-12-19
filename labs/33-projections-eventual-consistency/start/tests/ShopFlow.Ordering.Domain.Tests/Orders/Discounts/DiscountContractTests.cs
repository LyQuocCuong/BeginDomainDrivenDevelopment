using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Discounts;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Discounts;

/// <summary>
/// Lab 24 — ticket SF-2401 as ONE table, checked against every design. Each total was worked out by hand with
/// finance (anh Nam): percentages from tier to promotion to coupon, each on what is left, then the fixed amount,
/// then the 50% cap. Change the order in any design and the "full stack" rows go red.
/// </summary>
public class DiscountContractTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    private static readonly Dictionary<string, Coupon> Coupons = new()
    {
        ["WELCOME10"] = new Coupon("WELCOME10", 10m, Money.Vnd(200_000m), new DateOnly(2027, 12, 31)),
        ["BIG50"] = new Coupon("BIG50", 50m, Money.Vnd(0m), new DateOnly(2027, 12, 31)),
        ["GIAM100K"] = Coupon.AmountOffCoupon("GIAM100K", Money.Vnd(100_000m), Money.Vnd(800_000m), new DateOnly(2027, 12, 31)),
        ["GIAM50K"] = Coupon.AmountOffCoupon("GIAM50K", Money.Vnd(50_000m), Money.Vnd(0m), new DateOnly(2027, 12, 31)),
        ["EXPIRED"] = new Coupon("EXPIRED", 20m, Money.Vnd(0m), new DateOnly(2026, 11, 30)),
    };

    public sealed record Row(string Name, string Tier, int PaidOrders, decimal Subtotal, string[] CouponCodes,
        decimal? Discount, string? ReasonOrError)
    {
        public override string ToString() => Name;
    }

    public static readonly Row[] Table =
    [
        new("nothing applies", "Regular", 1, 1_000_000, [], 0, null),
        new("tier then promotion", "Gold", 3, 1_000_000, [], 145_000, "Gold member 5% + Promotion WELCOME-VIP"),
        new("first-time Silver", "Silver", 0, 600_000, [], 76_200, "Silver member 3% + Promotion WELCOME-VIP"),
        // 1.000.000 −5% → 950.000 −10% → 855.000 −10% → 769.500 −100.000 → 669.500
        new("full stack in order", "Gold", 3, 1_000_000, ["WELCOME10", "GIAM100K"], 330_500,
            "Gold member 5% + Promotion WELCOME-VIP + Coupon WELCOME10 + Coupon GIAM100K"),
        // 1.000.000 −8% → 920.000 −10% → 828.000 −50% → 414.000 −100.000 → 314.000 = 686.000 off → cap 500.000
        new("cap at 50%", "Platinum", 2, 1_000_000, ["BIG50", "GIAM100K"], 500_000,
            "Platinum member 8% + Promotion WELCOME-VIP + Coupon BIG50 + Coupon GIAM100K, capped at 50%"),
        // the amount coupon cannot exceed the 40.000 left, then the cap halves it
        new("amount larger than the goods", "Regular", 1, 40_000, ["GIAM50K"], 20_000, "Coupon GIAM50K, capped at 50%"),
        new("two percentage coupons", "Regular", 1, 1_000_000, ["WELCOME10", "BIG50"], null, "coupon.same_kind"),
        new("two amount coupons", "Regular", 1, 1_000_000, ["GIAM100K", "GIAM50K"], null, "coupon.same_kind"),
        new("expired coupon", "Regular", 1, 1_000_000, ["EXPIRED"], null, "coupon.expired"),
        new("amount coupon below its minimum", "Gold", 0, 300_000, ["GIAM100K"], null, "coupon.minimum_not_reached"),
    ];

    public static TheoryData<string, Row> Cases()
    {
        var data = new TheoryData<string, Row>();
        foreach (var design in Designs.Keys)
        foreach (var row in Table)
            data.Add(design, row);
        return data;
    }

    private static readonly Dictionary<string, IDiscountCalculator> Designs = new()
    {
        ["chain"] = new ChainCalculator(),
        ["pipeline"] = new PipelineCalculator(),
        ["rules"] = new RulesEngineCalculator(),
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_design_follows_the_discount_rules_of_finance(string design, Row row)
    {
        var customer = CustomerMother.Linh(MembershipTier.FromName(row.Tier));
        for (var i = 0; i < row.PaidOrders; i++) customer.RecordPaidOrder(Money.Vnd(100_000m));
        var request = new DiscountRequest(Money.Vnd(row.Subtotal), customer, [.. row.CouponCodes.Select(code => Coupons[code])],
            PromotionCatalog.Running, Today);

        var result = Designs[design].Calculate(request);

        if (row.Discount is null)
        {
            result.ShouldFailWith(row.ReasonOrError!);
            return;
        }
        var state = result.ShouldSucceed();
        state.Discount.ShouldBe(Money.Vnd(row.Discount.Value), $"{design}: {row.Name}");
        state.Reason(DiscountChain.MaximumDiscountRate).ShouldBe(row.ReasonOrError, $"{design}: {row.Name}");
    }
}
