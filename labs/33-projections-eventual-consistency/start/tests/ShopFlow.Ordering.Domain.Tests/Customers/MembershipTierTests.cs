using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Customers;

/// <summary>Lab 22 — what an enumeration class gives us that a C# enum does not.</summary>
public class MembershipTierTests
{
    [Fact]
    public void The_tiers_are_a_closed_ordered_list() =>
        MembershipTier.All.Select(t => t.Name).ShouldBe(["Regular", "Silver", "Gold", "Platinum"]);

    [Theory]
    [InlineData("Regular", 0, 500_000, 1)]
    [InlineData("Silver", 0.03, 500_000, 1)]
    [InlineData("Gold", 0.05, 500_000, 2)]
    [InlineData("Platinum", 0.08, 0, 3)]
    public void Each_tier_carries_its_own_benefits(string name, decimal discount, decimal freeShippingFrom, int points)
    {
        var tier = MembershipTier.FromName(name);

        tier.DiscountRate.ShouldBe(discount);
        tier.FreeStandardShippingFrom.ShouldBe(Money.Vnd(freeShippingFrom));
        tier.PointsMultiplier.ShouldBe(points);
    }

    [Fact]
    public void A_name_from_storage_or_a_request_becomes_the_same_value()
    {
        MembershipTier.FromName("gold").ShouldBeSameAs(MembershipTier.Gold);   // one instance per value
        MembershipTier.FromValue(2).ShouldBe(MembershipTier.Gold);
        MembershipTier.Gold.ToString().ShouldBe("Gold");
    }

    [Fact]
    public void An_unknown_name_is_refused_not_turned_into_a_number()
    {
        MembershipTier.TryFromName("Diamond", out _).ShouldBeFalse();
        Should.Throw<ArgumentException>(() => MembershipTier.FromName("Diamond")).Message.ShouldContain("Platinum");
        // Compare: an enum accepts anything — (OldTier)42 compiles, runs, and is stored as "42".
    }

    [Fact]
    public void Tiers_compare_by_rank()
    {
        (MembershipTier.FromName("Platinum") > MembershipTier.Gold).ShouldBeTrue();
        (MembershipTier.Silver >= MembershipTier.Gold).ShouldBeFalse();
        MembershipTier.All.Where(t => t >= MembershipTier.Gold).Select(t => t.Name).ShouldBe(["Gold", "Platinum"]);
    }

    [Theory]
    [InlineData("Regular", 502)]
    [InlineData("Gold", 1_004)]
    [InlineData("Platinum", 1_506)]
    public void Points_are_multiplied_by_the_tier(string tier, int expected)
    {
        var customer = Customer.Reconstitute(CustomerId.New(), "Tran Linh", new Email("linh@example.com"), MembershipTier.FromName(tier));

        customer.RecordPaidOrder(Money.Vnd(5_029_999m));

        customer.LoyaltyPoints.ShouldBe(expected);
    }
}
