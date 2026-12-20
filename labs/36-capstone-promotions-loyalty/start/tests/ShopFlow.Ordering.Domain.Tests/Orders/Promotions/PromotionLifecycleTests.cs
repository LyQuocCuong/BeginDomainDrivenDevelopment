using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Promotions;

/// <summary>Lab 36 — a promotion is an aggregate with a life: Marketing's decisions, and what checkout may offer.</summary>
public class PromotionLifecycleTests
{
    private static readonly DateTimeOffset Monday = new(2026, 11, 23, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Friday = Monday.AddDays(4);

    private static Promotion BlackFriday(DateTimeOffset? endsAt = null) =>
        Promotion.Draft(" black-friday ", 20m, Money.Vnd(1_000_000m), PromotionSegment.Everyone, Friday, endsAt ?? Friday.AddDays(3));

    [Fact]
    public void A_draft_is_offered_to_nobody()
    {
        var promotion = BlackFriday();

        (promotion.Code, promotion.Status).ShouldBe(("BLACK-FRIDAY", PromotionStatus.Draft));
        promotion.IsRunningAt(Friday.AddHours(1)).ShouldBeFalse();
    }

    [Fact]
    public void An_active_promotion_runs_inside_its_window_only()
    {
        var promotion = BlackFriday();
        promotion.Activate(Monday).ShouldSucceed();   // scheduled on Monday for Friday

        promotion.IsRunningAt(Friday.AddSeconds(-1)).ShouldBeFalse();
        promotion.IsRunningAt(Friday).ShouldBeTrue();
        promotion.IsRunningAt(Friday.AddDays(3).AddSeconds(-1)).ShouldBeTrue();
        promotion.IsRunningAt(Friday.AddDays(3)).ShouldBeFalse();   // the end is exclusive
    }

    [Fact]
    public void Pausing_stops_it_and_activating_again_resumes_it()
    {
        var promotion = BlackFriday();
        promotion.Activate(Monday);

        promotion.Pause().ShouldSucceed();
        promotion.IsRunningAt(Friday).ShouldBeFalse();

        promotion.Activate(Friday).ShouldSucceed();
        promotion.IsRunningAt(Friday).ShouldBeTrue();
    }

    [Fact]
    public void An_ended_promotion_cannot_come_back()
    {
        var promotion = BlackFriday();
        promotion.Activate(Monday);
        promotion.End().ShouldSucceed();

        promotion.Activate(Friday).ShouldFailWith(PromotionErrors.AlreadyEnded(""));
        promotion.IsRunningAt(Friday).ShouldBeFalse();
    }

    [Fact]
    public void A_promotion_whose_window_is_over_cannot_be_activated() =>
        BlackFriday().Activate(Friday.AddDays(10)).ShouldFailWith(PromotionErrors.WindowOver(""));

    [Fact]
    public void Only_a_running_promotion_can_be_paused() =>
        BlackFriday().Pause().ShouldFailWith(PromotionErrors.NotActive(""));

    [Fact]
    public void Each_decision_is_one_event_and_repeating_it_raises_none()
    {
        var promotion = BlackFriday();

        promotion.Activate(Monday);
        promotion.Activate(Monday);   // a double click
        promotion.Pause();

        promotion.PullDomainEvents().Select(e => e.GetType().Name).ShouldBe(["PromotionActivated", "PromotionPaused"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void A_promotion_gives_between_1_and_50_percent(decimal percentOff) =>
        Should.Throw<DomainException>(() =>
            Promotion.Draft("X", percentOff, Money.Vnd(0m), PromotionSegment.Everyone, Monday));

    [Fact]
    public void A_promotion_ends_after_it_starts() =>
        Should.Throw<DomainException>(() => BlackFriday(endsAt: Friday));

    [Theory]
    [InlineData("Everyone", "every customer")]
    [InlineData("VipMembers", "VIP member")]
    [InlineData("FirstTimeBuyers", "first-time buyer")]
    [InlineData("VipMembersOrFirstTimeBuyers", "(VIP member OR first-time buyer)")]
    public void A_segment_name_stands_for_a_specification(string segment, string rule) =>
        PromotionSegment.FromName(segment).Rule.Description.ShouldBe(rule);
}
