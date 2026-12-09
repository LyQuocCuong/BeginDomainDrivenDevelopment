namespace ShopFlow.EventCatalog.Promotions;

public sealed record PromotionLaunched(Guid PromotionId, string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record CouponIssued(string CouponCode, Guid PromotionId, int UsageLimit, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record CouponRedeemed(string CouponCode, Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;
