using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Discounts;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Discounts;

/// <summary>Lab 24 — what is specific to a CHAIN: who comes after whom, and who may stop it.</summary>
public class DiscountChainTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    [Fact]
    public void The_standard_chain_runs_in_the_order_agreed_with_finance()   // glossary: "Discount order"
    {
        var steps = new List<string>();
        for (var handler = DiscountChain.Standard; handler is not null; handler = handler.Successor)
            steps.Add(handler.GetType().Name);

        steps.ShouldBe([nameof(CouponRules), nameof(MemberDiscount), nameof(PromotionDiscount), nameof(PercentCouponDiscount),
            nameof(AmountCouponDiscount), nameof(DiscountCap)]);
    }

    [Fact]
    public void A_refusal_stops_the_chain_nothing_after_it_runs()
    {
        var spy = new Spy();
        var chain = DiscountChain.Of(new CouponRules(), spy);
        var expired = new Coupon("OLD", 10m, Money.Vnd(0m), new DateOnly(2026, 1, 1));

        chain.Handle(Request([expired]), DiscountState.Start(Money.Vnd(1_000_000m))).ShouldFailWith("coupon.expired");

        spy.Called.ShouldBeFalse();
    }

    [Fact]
    public void Each_handler_passes_on_by_itself()
    {
        var spy = new Spy();
        var chain = DiscountChain.Of(new MemberDiscount(), spy);

        chain.Handle(Request([]), DiscountState.Start(Money.Vnd(1_000_000m))).ShouldSucceed();

        spy.Called.ShouldBeTrue();
        spy.Seen!.Discount.ShouldBe(Money.Vnd(50_000m));   // the spy sees the state AFTER the member discount
    }

    [Fact]
    public void A_handler_belongs_to_one_chain_only()
    {
        var shared = new MemberDiscount();
        DiscountChain.Of(shared, new DiscountCap(0.5m));

        Should.Throw<InvalidOperationException>(() => DiscountChain.Of(shared, new DiscountCap(0.3m)));
    }

    [Fact]
    public void The_cap_remembers_what_it_cut()
    {
        var state = DiscountState.Start(Money.Vnd(1_000_000m)).Add("big", Money.Vnd(700_000m)).CapAt(Money.Vnd(500_000m));

        state.Discount.ShouldBe(Money.Vnd(500_000m));
        state.CappedFrom.ShouldBe(Money.Vnd(700_000m));
        state.Applied.ShouldHaveSingleItem().Amount.ShouldBe(Money.Vnd(700_000m));   // the invoice still shows each line
    }

    private static DiscountRequest Request(Coupon[] coupons) =>
        new(Money.Vnd(1_000_000m), CustomerMother.Linh(MembershipTier.Gold), coupons, [], Today);

    private sealed class Spy : DiscountHandler
    {
        public bool Called { get; private set; }
        public DiscountState? Seen { get; private set; }

        public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state)
        {
            (Called, Seen) = (true, state);
            return Next(request, state);
        }
    }
}
