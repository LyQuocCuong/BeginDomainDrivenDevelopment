using System.Linq.Expressions;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Customers;

public class CustomerSpecificationTests
{
    [Theory]
    [InlineData("Regular", false)]
    [InlineData("Silver", false)]
    [InlineData("Gold", true)]
    [InlineData("Platinum", true)]
    public void A_vip_member_is_gold_or_above(string tier, bool vip) =>
        new IsVipMember().IsSatisfiedBy(CustomerMother.Linh(MembershipTier.FromName(tier))).ShouldBe(vip);

    [Fact]
    public void A_customer_is_a_first_time_buyer_until_one_of_her_orders_is_paid()
    {
        var linh = CustomerMother.Linh();
        new IsFirstTimeBuyer().IsSatisfiedBy(linh).ShouldBeTrue();

        linh.RecordPaidOrder(Money.Vnd(250_000m));

        linh.PaidOrders.ShouldBe(1);
        new IsFirstTimeBuyer().IsSatisfiedBy(linh).ShouldBeFalse();
    }

    [Fact]
    public void Has_tier_is_exactly_that_tier()
    {
        new HasTier(MembershipTier.Gold).IsSatisfiedBy(CustomerMother.Linh(MembershipTier.Gold)).ShouldBeTrue();
        new HasTier(MembershipTier.Gold).IsSatisfiedBy(CustomerMother.Linh(MembershipTier.Platinum)).ShouldBeFalse();
    }

    /// <summary>
    /// Fast guard for the SQL side (no Docker needed): the tier column holds NAMES, so the database can only test it
    /// for equality. A &lt;, &gt;, &lt;= or &gt;= on a tier would compile, pass every in-memory test, and pick the wrong
    /// customers in PostgreSQL ("Tier" &gt;= 'Gold' is alphabetical).
    /// </summary>
    [Fact]
    public void A_customer_rule_never_orders_tiers_because_SQL_would_compare_their_names()
    {
        ExpressionType[] ordering =
            [ExpressionType.GreaterThan, ExpressionType.GreaterThanOrEqual, ExpressionType.LessThan, ExpressionType.LessThanOrEqual];
        var rule = new IsVipMember().Or(new IsFirstTimeBuyer()).ToExpression();

        ExpressionNodes.Of<BinaryExpression>(rule.Body)
            .Where(node => ordering.Contains(node.NodeType) && node.Left.Type == typeof(MembershipTier))
            .ShouldBeEmpty();
    }
}
