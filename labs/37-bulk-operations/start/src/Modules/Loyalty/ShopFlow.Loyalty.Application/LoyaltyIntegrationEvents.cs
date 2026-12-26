using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Loyalty.Contracts;
using ShopFlow.Loyalty.Domain;

namespace ShopFlow.Loyalty.Application;

/// <summary>
/// Lab 36 — of Loyalty's domain events, only a tier change matters outside (Ordering prices with it). PointsEarned and
/// PointsReversed stay inside: nobody else needs every point, and publishing them would make them a contract.
/// </summary>
public sealed class LoyaltyIntegrationEvents(TimeProvider? clock = null) : IntegrationEventMapper(clock)
{
    protected override object? Map(IDomainEvent domainEvent, DateTimeOffset now) => domainEvent switch
    {
        TierUpgraded upgraded => new MembershipTierChangedIntegrationEvent(
            Guid.CreateVersion7(now), upgraded.MemberId.Value, upgraded.To.Name, upgraded.From.Name, upgraded.At),
        _ => null,
    };
}
