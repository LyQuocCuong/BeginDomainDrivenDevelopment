using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Loyalty.Domain;

/// <summary>
/// Lab 36 — a tier as the LOYALTY context sees it: how many points a member needs to reach it and how fast she earns.
/// Ordering has its own MembershipTier (what a tier gives at checkout). Same names — the published language of
/// MembershipTierChangedIntegrationEvent — two models, each answering its own context's questions. Sharing one class
/// would make every change of a pricing benefit a change of the loyalty rules, and the other way round.
/// </summary>
public sealed class LoyaltyTier : Enumeration<LoyaltyTier>
{
    public static readonly LoyaltyTier Regular = new(0, nameof(Regular), reachedAt: 0, multiplier: 1);
    public static readonly LoyaltyTier Silver = new(1, nameof(Silver), reachedAt: 1_000, multiplier: 1);
    public static readonly LoyaltyTier Gold = new(2, nameof(Gold), reachedAt: 5_000, multiplier: 2);
    public static readonly LoyaltyTier Platinum = new(3, nameof(Platinum), reachedAt: 20_000, multiplier: 3);

    private LoyaltyTier(int value, string name, int reachedAt, int multiplier) : base(value, name)
    {
        ReachedAt = reachedAt;
        Multiplier = multiplier;
    }

    /// <summary>The balance from which a member qualifies for this tier.</summary>
    public int ReachedAt { get; }

    /// <summary>Points per 10.000 đ paid, times this (Marketing SF-1802: Gold ×2, Platinum ×3).</summary>
    public int Multiplier { get; }

    /// <summary>The highest tier a balance qualifies for.</summary>
    public static LoyaltyTier For(int balance) => All.Last(tier => balance >= tier.ReachedAt);

    public LoyaltyTier? Next => All.FirstOrDefault(tier => tier > this);
}
