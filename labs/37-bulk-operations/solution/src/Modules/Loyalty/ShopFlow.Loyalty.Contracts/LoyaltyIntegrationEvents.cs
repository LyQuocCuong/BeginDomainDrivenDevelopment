namespace ShopFlow.Loyalty.Contracts;

// Lab 36 — what the Loyalty context tells the rest of ShopFlow. Same rules as Ordering's contract (Lab 27/29): primitives
// only, past tense, self-contained, changed only by adding fields.

/// <summary>Where Loyalty publishes its events (RabbitMQ). Subscribers bind their own queues to it.</summary>
public static class LoyaltyTopology
{
    public const string EventsExchange = "loyalty.events";
}

/// <summary>
/// A member reached a new tier. <see cref="Tier"/> is the tier's NAME ("Regular", "Silver", "Gold", "Platinum") — the
/// published language both contexts agree on; each one maps it to its own model.
/// One fact, not "LoyaltyAccountUpdated { everything }": Ordering cares about tiers, not about every point.
/// </summary>
public sealed record MembershipTierChangedIntegrationEvent(
    Guid EventId, Guid CustomerId, string Tier, string PreviousTier, DateTimeOffset OccurredAt);
