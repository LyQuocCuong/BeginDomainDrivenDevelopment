using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Loyalty.Domain;

/// <summary>The member's id IS the customer's id — the same person in two contexts, two models.</summary>
public readonly record struct MemberId(Guid Value)
{
    public override string ToString() => Value.ToString();
}

public enum EntryKind
{
    Earned,
    Reversed,
}

/// <summary>
/// One line of the points ledger — the answer to "why do I have 1.234 points?".
/// <see cref="Reference"/> makes a line unique: the ORDER for points earned (one order earns once), the REFUND event for
/// points taken back (one order may be refunded several times, a redelivered refund must not count twice).
/// </summary>
public sealed record PointsEntry(EntryKind Kind, Guid OrderId, Guid Reference, int Points, int Multiplier, DateTimeOffset At)
{
    /// <summary>EF Core only: a complex collection is materialized through a parameterless constructor.</summary>
    private PointsEntry() : this(default, default, default, 0, 0, default) { }
}

/// <summary>
/// Lab 36 — the AGGREGATE of the Loyalty context: one member's points and tier.
/// Its invariants, all checked here and nowhere else:
/// <list type="bullet">
///   <item>an order earns points ONCE, however many times "order paid" is delivered (at-least-once messaging);</item>
///   <item>points = 1 per 10.000 đ paid (rounded down) × the tier's multiplier AT THE TIME OF EARNING;</item>
///   <item>a refund takes back what that money earned — never more than the order earned, never below 0;</item>
///   <item>the tier follows the balance UP. It never goes down here: Marketing re-qualifies members once a year
///         (a hot spot of the Event Storming, a ticket of its own).</item>
/// </list>
/// Small on purpose: no profile, no address, no order lines — those belong to other contexts.
/// </summary>
public sealed class LoyaltyAccount : AggregateRoot<MemberId>
{
    /// <summary>10.000 đ earns one point (before the multiplier).</summary>
    public static readonly Money PointValue = Money.Vnd(10_000m);

    private readonly List<PointsEntry> _entries = [];

    private LoyaltyAccount(MemberId id, LoyaltyTier tier, int balance) : base(id)
    {
        Tier = tier;
        Balance = balance;
    }

    /// <summary>EF Core only.</summary>
    private LoyaltyAccount() : base(new MemberId(Guid.CreateVersion7())) => Tier = LoyaltyTier.Regular;

    /// <summary>A new member — every customer starts as Regular, with no points.</summary>
    public static LoyaltyAccount Open(MemberId member) => new(member, LoyaltyTier.Regular, 0);

    /// <summary>A member who already had a tier and points before this context existed (initial load from Ordering).</summary>
    public static LoyaltyAccount Migrate(MemberId member, LoyaltyTier tier, int balance) =>
        balance < 0 ? throw new DomainException("A balance is never negative.") : new(member, tier, balance);

    public int Balance { get; private set; }
    public LoyaltyTier Tier { get; private set; }
    public IReadOnlyList<PointsEntry> Entries => _entries;

    /// <summary>The customer paid an order: earn its points (once).</summary>
    /// <returns>The points earned now — 0 if this order had already earned them.</returns>
    public int Earn(Guid orderId, Money amountPaid, DateTimeOffset at)
    {
        // TODO Lab 36 (1): the first rule of the Event Storming board (README 🛠️ step 3).
        //   • an order that already EARNED (an Earned entry for this orderId) earns nothing again → return 0;
        //   • points = PointsFor(amountPaid, Tier.Multiplier); 0 points → no entry, no event, return 0;
        //   • add an Earned entry (Reference = orderId, Multiplier = Tier.Multiplier), add to Balance,
        //     Raise(new PointsEarned(...)), then PromoteIfQualified(at); return the points.
        _ = orderId; _ = amountPaid; _ = at;
        throw new NotImplementedException("TODO Lab 36 (1): LoyaltyAccount.Earn");
    }

    /// <summary>Money of an order went back to the customer: take back the points that money earned.</summary>
    /// <param name="refundId">Tells two refunds of the same order apart (the refund event's id).</param>
    /// <returns>The points taken back now — 0 for a redelivered refund or an order that earned nothing.</returns>
    public int Reverse(Guid orderId, Guid refundId, Money refunded, DateTimeOffset at)
    {
        // TODO Lab 36 (2): take back what the refunded money earned.
        //   • a refund already applied (a Reversed entry whose Reference == refundId) → return 0;
        //   • no Earned entry for this order → return 0;
        //   • points = PointsFor(refunded, earned.Multiplier) — the multiplier OF THE EARNING, not today's tier —
        //     capped at (what the order earned − what was already reversed for it) and at Balance;
        //   • add a Reversed entry (Reference = refundId), subtract from Balance, Raise(new PointsReversed(...)).
        _ = orderId; _ = refundId; _ = refunded; _ = at;
        throw new NotImplementedException("TODO Lab 36 (2): LoyaltyAccount.Reverse");
    }

    /// <summary>How far to the next tier — what the app shows under the balance.</summary>
    public int PointsToNextTier => Tier.Next is { } next ? Math.Max(0, next.ReachedAt - Balance) : 0;

    private void PromoteIfQualified(DateTimeOffset at)
    {
        // TODO Lab 36 (3): the tier follows the balance UP (LoyaltyTier.For(Balance)), never down. When it changes,
        // Raise(new TierUpgraded(Id, previous, qualified, at)) — ONE event, even when a big order skips a tier.
        _ = at;
    }

    private static int PointsFor(Money amount, int multiplier)
    {
        if (amount.Currency != PointValue.Currency)
            throw new DomainException($"Points are earned on {PointValue.Currency.Code} amounts, not {amount.Currency.Code}.");
        return (int)(amount.Amount / PointValue.Amount) * multiplier;
    }
}

// Domain events of the Loyalty context — each one a fact a member would recognise.

public sealed record PointsEarned(MemberId MemberId, Guid OrderId, int Points, int Balance) : IDomainEvent;

public sealed record PointsReversed(MemberId MemberId, Guid OrderId, int Points, int Balance) : IDomainEvent;

public sealed record TierUpgraded(MemberId MemberId, LoyaltyTier From, LoyaltyTier To, DateTimeOffset At) : IDomainEvent;

public interface ILoyaltyAccountRepository
{
    Task<LoyaltyAccount?> GetAsync(MemberId member, CancellationToken ct = default);

    Task AddAsync(LoyaltyAccount account, CancellationToken ct = default);
}
