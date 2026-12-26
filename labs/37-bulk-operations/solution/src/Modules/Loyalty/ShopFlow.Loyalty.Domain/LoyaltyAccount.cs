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
        if (_entries.Any(e => e.Kind == EntryKind.Earned && e.OrderId == orderId)) return 0;   // redelivered: already counted

        var points = PointsFor(amountPaid, Tier.Multiplier);
        if (points == 0) return 0;

        _entries.Add(new PointsEntry(EntryKind.Earned, orderId, orderId, points, Tier.Multiplier, at));
        Balance += points;
        Raise(new PointsEarned(Id, orderId, points, Balance));
        PromoteIfQualified(at);
        return points;
    }

    /// <summary>Money of an order went back to the customer: take back the points that money earned.</summary>
    /// <param name="refundId">Tells two refunds of the same order apart (the refund event's id).</param>
    /// <returns>The points taken back now — 0 for a redelivered refund or an order that earned nothing.</returns>
    public int Reverse(Guid orderId, Guid refundId, Money refunded, DateTimeOffset at)
    {
        if (_entries.Any(e => e.Kind == EntryKind.Reversed && e.Reference == refundId)) return 0;   // redelivered

        var earned = _entries.SingleOrDefault(e => e.Kind == EntryKind.Earned && e.OrderId == orderId);
        if (earned is null) return 0;   // paid before Loyalty existed, or too small to earn: nothing to take back

        var alreadyReversed = _entries.Where(e => e.Kind == EntryKind.Reversed && e.OrderId == orderId).Sum(e => e.Points);
        // The multiplier of the EARNING, not today's: a member who became Gold since must not lose ×2 points she got at ×1.
        var points = Math.Min(Math.Min(PointsFor(refunded, earned.Multiplier), earned.Points - alreadyReversed), Balance);
        if (points <= 0) return 0;

        _entries.Add(new PointsEntry(EntryKind.Reversed, orderId, refundId, points, earned.Multiplier, at));
        Balance -= points;
        Raise(new PointsReversed(Id, orderId, points, Balance));
        return points;
    }

    /// <summary>How far to the next tier — what the app shows under the balance.</summary>
    public int PointsToNextTier => Tier.Next is { } next ? Math.Max(0, next.ReachedAt - Balance) : 0;

    private void PromoteIfQualified(DateTimeOffset at)
    {
        var qualified = LoyaltyTier.For(Balance);
        if (qualified <= Tier) return;

        var previous = Tier;
        Tier = qualified;
        Raise(new TierUpgraded(Id, previous, qualified, at));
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
