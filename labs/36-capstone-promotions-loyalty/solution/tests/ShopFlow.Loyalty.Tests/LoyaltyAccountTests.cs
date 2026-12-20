using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Loyalty.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Loyalty.Tests;

/// <summary>Lab 36 — the Loyalty aggregate's rules, from the Event Storming's yellow stickies (README 🛠️ step 3).</summary>
public class LoyaltyAccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly MemberId An = new(Guid.Parse("0193f0aa-0000-7000-8000-0000000000b1"));

    private static LoyaltyAccount Account(LoyaltyTier? tier = null, int balance = 0) =>
        tier is null ? LoyaltyAccount.Open(An) : LoyaltyAccount.Migrate(An, tier, balance);

    [Fact]
    public void One_point_per_10_000_dong_paid_rounded_down()
    {
        var account = Account();

        account.Earn(Guid.NewGuid(), Money.Vnd(1_259_999m), Now).ShouldBe(125);

        account.Balance.ShouldBe(125);
        account.Entries.ShouldHaveSingleItem().Kind.ShouldBe(EntryKind.Earned);
    }

    [Theory]
    [InlineData("Regular", 0, 100)]
    [InlineData("Silver", 1_000, 100)]
    [InlineData("Gold", 5_000, 200)]
    [InlineData("Platinum", 20_000, 300)]
    public void The_tier_multiplies_the_points(string tier, int balance, int earned) =>
        Account(LoyaltyTier.FromName(tier), balance).Earn(Guid.NewGuid(), Money.Vnd(1_000_000m), Now).ShouldBe(earned);

    [Fact]
    public void An_order_earns_once_however_many_times_its_payment_is_delivered()
    {
        var account = Account();
        var order = Guid.NewGuid();

        account.Earn(order, Money.Vnd(1_000_000m), Now);
        account.Earn(order, Money.Vnd(1_000_000m), Now.AddSeconds(5)).ShouldBe(0);   // at-least-once delivery

        account.Balance.ShouldBe(100);
        account.PullDomainEvents().OfType<PointsEarned>().ShouldHaveSingleItem();
    }

    [Fact]
    public void Less_than_10_000_dong_earns_nothing_and_leaves_no_entry()
    {
        var account = Account();

        account.Earn(Guid.NewGuid(), Money.Vnd(9_999m), Now).ShouldBe(0);

        account.Entries.ShouldBeEmpty();
        account.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Reaching_1_000_points_makes_a_regular_member_silver()
    {
        var account = Account(LoyaltyTier.Regular, 950);

        account.Earn(Guid.NewGuid(), Money.Vnd(500_000m), Now);

        account.Tier.ShouldBe(LoyaltyTier.Silver);
        var upgraded = account.PullDomainEvents().OfType<TierUpgraded>().ShouldHaveSingleItem();
        (upgraded.From, upgraded.To, upgraded.At).ShouldBe((LoyaltyTier.Regular, LoyaltyTier.Silver, Now));
    }

    [Fact]
    public void A_big_order_can_skip_a_tier_in_one_upgrade()
    {
        var account = Account();

        account.Earn(Guid.NewGuid(), Money.Vnd(60_000_000m), Now);   // 6.000 points at ×1

        account.Tier.ShouldBe(LoyaltyTier.Gold);
        var upgraded = account.PullDomainEvents().OfType<TierUpgraded>().ShouldHaveSingleItem();
        upgraded.From.ShouldBe(LoyaltyTier.Regular);
    }

    [Fact]
    public void A_refund_takes_back_what_that_money_earned_and_never_more_than_the_order_earned()
    {
        var account = Account();
        var order = Guid.NewGuid();
        account.Earn(order, Money.Vnd(1_000_000m), Now);   // 100

        account.Reverse(order, Guid.NewGuid(), Money.Vnd(300_000m), Now).ShouldBe(30);
        account.Reverse(order, Guid.NewGuid(), Money.Vnd(800_000m), Now).ShouldBe(70);   // capped: 30 + 70 = what it earned

        account.Balance.ShouldBe(0);
    }

    [Fact]
    public void A_redelivered_refund_takes_points_back_once()
    {
        var account = Account();
        var order = Guid.NewGuid();
        var refund = Guid.NewGuid();
        account.Earn(order, Money.Vnd(1_000_000m), Now);

        account.Reverse(order, refund, Money.Vnd(500_000m), Now);
        account.Reverse(order, refund, Money.Vnd(500_000m), Now).ShouldBe(0);

        account.Balance.ShouldBe(50);
    }

    [Fact]
    public void A_refund_uses_the_multiplier_of_the_earning_not_today_s_tier()
    {
        var account = Account(LoyaltyTier.Regular, 0);
        var smallOrder = Guid.NewGuid();
        account.Earn(smallOrder, Money.Vnd(1_000_000m), Now);              // 100 at ×1
        account.Earn(Guid.NewGuid(), Money.Vnd(50_000_000m), Now);         // 5.000 at ×1 → Gold (×2 from now on)

        account.Reverse(smallOrder, Guid.NewGuid(), Money.Vnd(1_000_000m), Now).ShouldBe(100);   // not 200
    }

    [Fact]
    public void A_refund_of_an_order_that_earned_nothing_here_changes_nothing()
    {
        var account = Account(LoyaltyTier.Gold, 5_000);   // migrated: her old orders earned in Ordering, not here

        account.Reverse(Guid.NewGuid(), Guid.NewGuid(), Money.Vnd(1_000_000m), Now).ShouldBe(0);

        account.Balance.ShouldBe(5_000);
    }

    [Fact]
    public void The_tier_does_not_go_down_with_a_refund()
    {
        var account = Account(LoyaltyTier.Regular, 950);
        var order = Guid.NewGuid();
        account.Earn(order, Money.Vnd(500_000m), Now);   // 1.000 → Silver

        account.Reverse(order, Guid.NewGuid(), Money.Vnd(500_000m), Now);

        (account.Balance, account.Tier).ShouldBe((950, LoyaltyTier.Silver));   // yearly re-qualification is another ticket
    }

    [Fact]
    public void Points_are_earned_on_dong_only() =>
        Should.Throw<DomainException>(() => Account().Earn(Guid.NewGuid(), new Money(100m, Currency.Usd), Now));

    [Theory]
    [InlineData(0, "Regular", 1_000)]
    [InlineData(999, "Regular", 1)]
    [InlineData(1_000, "Silver", 4_000)]
    [InlineData(19_999, "Gold", 1)]
    [InlineData(25_000, "Platinum", 0)]
    public void How_far_to_the_next_tier(int balance, string tier, int toNext)
    {
        var account = Account(LoyaltyTier.For(balance), balance);

        (account.Tier.Name, account.PointsToNextTier).ShouldBe((tier, toNext));
    }

    [Fact]
    public void A_balance_is_never_negative() =>
        Should.Throw<DomainException>(() => LoyaltyAccount.Migrate(An, LoyaltyTier.Regular, -1));
}
