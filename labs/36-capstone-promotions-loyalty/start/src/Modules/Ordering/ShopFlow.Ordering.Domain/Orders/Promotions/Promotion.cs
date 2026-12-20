using System.Linq.Expressions;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders.Promotions;

/// <summary>What a promotion rule looks at during checkout: who buys, and for how much.</summary>
public sealed record PromotionCandidate(Customer Customer, Money Subtotal);

/// <summary>Strictly over the threshold: 500.000 đ exactly does NOT qualify for "over 500k".</summary>
public sealed class SubtotalOver(Money threshold) : Specification<PromotionCandidate>
{
    // In memory only (a checkout is not a table): Money's own > operator is fine here.
    public override Expression<Func<PromotionCandidate, bool>> ToExpression() => candidate => candidate.Subtotal > threshold;
    public override string Description => $"subtotal over {threshold}";
}

public readonly record struct PromotionId(Guid Value)
{
    public static PromotionId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>Lab 36: where a campaign is in its life. Only an ACTIVE promotion inside its window is offered at checkout.</summary>
public enum PromotionStatus
{
    Draft,
    Active,
    Paused,
    Ended,
}

/// <summary>
/// Lab 36 — WHO a campaign targets, as Marketing names it. The rule itself stays a specification in code (Lab 23); what
/// Marketing stores is the NAME of a segment. A new segment is a new line here and a deployment — a rules engine that
/// stores arbitrary expressions in the database was considered and rejected (README ⚖️).
/// </summary>
public sealed class PromotionSegment : Enumeration<PromotionSegment>
{
    public static readonly PromotionSegment Everyone = new(0, nameof(Everyone), () => Specification<Customer>.Where("every customer", _ => true));
    public static readonly PromotionSegment VipMembers = new(1, nameof(VipMembers), () => new IsVipMember());
    public static readonly PromotionSegment FirstTimeBuyers = new(2, nameof(FirstTimeBuyers), () => new IsFirstTimeBuyer());
    public static readonly PromotionSegment VipMembersOrFirstTimeBuyers =
        new(3, nameof(VipMembersOrFirstTimeBuyers), () => new IsVipMember().Or(new IsFirstTimeBuyer()));

    private readonly Lazy<Specification<Customer>> _rule;

    private PromotionSegment(int value, string name, Func<Specification<Customer>> rule) : base(value, name) =>
        _rule = new Lazy<Specification<Customer>>(rule);

    /// <summary>The customers of this segment — checked in memory at checkout and run as SQL for the audience count.</summary>
    public Specification<Customer> Rule => _rule.Value;
}

/// <summary>
/// Lab 23 — a percentage-off campaign of Marketing. Two parts, kept apart on purpose:
/// <list type="bullet">
///   <item><see cref="Audience"/> — a rule about the CUSTOMER only, so it also runs as SQL (how many customers does the
///         campaign target?);</item>
///   <item><see cref="Eligibility"/> — the full checkout rule: <c>subtotal over X AND audience</c>, checked in memory by
///         <see cref="PricingService"/>.</item>
/// </list>
/// Lab 36 — an AGGREGATE of its own, stored, with a life: Marketing drafts a campaign, activates it, pauses it, ends it —
/// without a deployment (Lab 23 kept the campaigns in a static list). Its invariants: a code, 1–50% off, a window that
/// ends after it starts, and a lifecycle that never comes back from Ended. It does NOT count its uses: a counter written
/// by every checkout would make this one row the hottest record of Black Friday (README ⚖️ "budget").
/// </summary>
public sealed class Promotion : AggregateRoot<PromotionId>
{
    private Specification<PromotionCandidate>? _eligibility;

    private Promotion(PromotionId id, string code, decimal percentOff, Money threshold, PromotionSegment segment,
        DateTimeOffset startsAt, DateTimeOffset? endsAt, PromotionStatus status) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException("A promotion needs a code.");
        if (percentOff is <= 0 or > 50) throw new DomainException("A promotion gives between 1% and 50% off.");
        if (endsAt is { } end && end <= startsAt) throw new DomainException("A promotion must end after it starts.");

        Code = code.Trim().ToUpperInvariant();
        PercentOff = percentOff;
        Threshold = threshold;
        Segment = segment;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Status = status;
    }

    /// <summary>EF Core only (Lab 16): the values are set from the columns.</summary>
    private Promotion() : base(PromotionId.New())
    {
        Code = null!;
        Threshold = null!;
        Segment = null!;
    }

    /// <summary>A new campaign, not offered to anyone yet: Marketing activates it when it is ready.</summary>
    public static Promotion Draft(string code, decimal percentOff, Money subtotalOver, PromotionSegment segment,
        DateTimeOffset startsAt, DateTimeOffset? endsAt = null) =>
        new(PromotionId.New(), code, percentOff, subtotalOver, segment, startsAt, endsAt, PromotionStatus.Draft);

    /// <summary>A campaign that already exists elsewhere (seed data, tests) — keeps its id and status.</summary>
    public static Promotion Reconstitute(PromotionId id, string code, decimal percentOff, Money subtotalOver,
        PromotionSegment segment, DateTimeOffset startsAt, DateTimeOffset? endsAt, PromotionStatus status) =>
        new(id, code, percentOff, subtotalOver, segment, startsAt, endsAt, status);

    public string Code { get; private set; }
    public decimal PercentOff { get; private set; }
    public Money Threshold { get; private set; }
    public PromotionSegment Segment { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset? EndsAt { get; private set; }
    public PromotionStatus Status { get; private set; }

    public Specification<Customer> Audience => Segment.Rule;

    public Specification<PromotionCandidate> Eligibility =>
        _eligibility ??= new SubtotalOver(Threshold).And(Audience.For<PromotionCandidate>(candidate => candidate.Customer));

    public bool AppliesTo(PromotionCandidate candidate) => Eligibility.IsSatisfiedBy(candidate);

    public string Label => $"Promotion {Code}";

    /// <summary>Offered at checkout right now: active AND inside its window (a scheduled campaign starts by itself).</summary>
    // TODO Lab 36 (5): an ACTIVE promotion runs only inside its window: StartsAt <= now, and before EndsAt (exclusive)
    // when it has one. Today a campaign scheduled for Friday is offered on Monday.
    public bool IsRunningAt(DateTimeOffset now) => Status == PromotionStatus.Active;

    public Result Activate(DateTimeOffset now)
    {
        if (Status == PromotionStatus.Ended) return PromotionErrors.AlreadyEnded(Code);
        if (EndsAt is { } end && end <= now) return PromotionErrors.WindowOver(Code);
        if (Status == PromotionStatus.Active) return Result.Success();   // asking twice changes nothing

        Status = PromotionStatus.Active;
        Raise(new PromotionActivated(Id, Code, StartsAt, EndsAt));
        return Result.Success();
    }

    public Result Pause()
    {
        if (Status != PromotionStatus.Active) return PromotionErrors.NotActive(Code);

        Status = PromotionStatus.Paused;
        Raise(new PromotionPaused(Id, Code));
        return Result.Success();
    }

    /// <summary>For good: an ended campaign is history (orders refer to its code) and is never offered again.</summary>
    public Result End()
    {
        if (Status == PromotionStatus.Ended) return Result.Success();

        Status = PromotionStatus.Ended;
        Raise(new PromotionEnded(Id, Code));
        return Result.Success();
    }
}

// Domain events — named after what Marketing DID, never "PromotionUpdated" (a CRUD event tells a listener nothing).
public sealed record PromotionActivated(PromotionId PromotionId, string Code, DateTimeOffset StartsAt, DateTimeOffset? EndsAt) : IDomainEvent;

public sealed record PromotionPaused(PromotionId PromotionId, string Code) : IDomainEvent;

public sealed record PromotionEnded(PromotionId PromotionId, string Code) : IDomainEvent;

/// <summary>
/// Lab 36: the campaign of Lab 23, now SEED data — the first row of the promotions store (in memory and in PostgreSQL,
/// same id). Each call returns a NEW instance: a promotion is mutable now, a shared static one would leak between tests.
/// </summary>
public static class PromotionCatalog
{
    public static readonly PromotionId WelcomeVipId = new(Guid.Parse("0193f0aa-0000-7000-8000-0000000000a1"));

    /// <summary>Ticket SF-2301 (Mai): 10% off an order over 500k for VIP members OR first-time buyers.</summary>
    public static Promotion WelcomeVip => Promotion.Reconstitute(WelcomeVipId, "WELCOME-VIP", 10m, Money.Vnd(500_000m),
        PromotionSegment.VipMembersOrFirstTimeBuyers, new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), null,
        PromotionStatus.Active);

    public static IReadOnlyList<Promotion> Running => [WelcomeVip];
}

public static class PromotionErrors
{
    public static Error NotFound(string code) => Error.NotFound("promotion.not_found", $"There is no promotion '{code}'.");

    public static Error CodeTaken(string code) => new("promotion.code_taken", $"A promotion '{code}' already exists.");

    public static Error AlreadyEnded(string code) => new("promotion.ended", $"Promotion {code} has ended and cannot run again.");

    public static Error WindowOver(string code) => new("promotion.window_over", $"Promotion {code} ends before now.");

    public static Error NotActive(string code) => new("promotion.not_active", $"Promotion {code} is not running.");
}

/// <summary>Lab 36: the promotions store, from the checkout's side (aggregates, for the domain to decide with).</summary>
public interface IPromotionRepository
{
    Task<Promotion?> FindAsync(string code, CancellationToken ct = default);

    /// <summary>The promotions Marketing switched on. Whether each one runs NOW is the aggregate's call (IsRunningAt).</summary>
    Task<IReadOnlyList<Promotion>> ListActiveAsync(CancellationToken ct = default);

    Task AddAsync(Promotion promotion, CancellationToken ct = default);
}
