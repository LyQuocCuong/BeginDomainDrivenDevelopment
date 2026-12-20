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
        // TODO Lab 36 (4): a TierUpgraded becomes a MembershipTierChangedIntegrationEvent (new id from `now`, the member's
        // id, the tier NAMES — the published language — and the time of the upgrade). Nothing else leaves Loyalty.
        _ => null,
    };
}
