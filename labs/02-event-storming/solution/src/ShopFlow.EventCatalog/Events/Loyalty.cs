namespace ShopFlow.EventCatalog.Loyalty;

public sealed record LoyaltyPointsEarned(string CustomerEmail, Guid OrderId, int Points, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record LoyaltyPointsRedeemed(string CustomerEmail, Guid OrderId, int Points, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Points taken back after a refund (hotspot H5: nobody does this today).</summary>
public sealed record LoyaltyPointsClawedBack(string CustomerEmail, Guid OrderId, int Points, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record MembershipTierUpgraded(string CustomerEmail, string NewTier, DateTimeOffset OccurredAt) : IDomainEvent;
