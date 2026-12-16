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

/// <summary>
/// Lab 23 — a percentage-off campaign of Marketing. Two parts, kept apart on purpose:
/// <list type="bullet">
///   <item><see cref="Audience"/> — a rule about the CUSTOMER only, so it also runs as SQL (how many customers does the
///         campaign target?);</item>
///   <item><see cref="Eligibility"/> — the full checkout rule: <c>subtotal over X AND audience</c>, checked in memory by
///         <see cref="PricingService"/>.</item>
/// </list>
/// The audience is written once and reused by both, through <see cref="Specification{T}.For{TOuter}"/>.
/// </summary>
public sealed class Promotion
{
    public Promotion(string code, decimal percentOff, Money subtotalOver, Specification<Customer> audience)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException("A promotion needs a code.");
        if (percentOff is <= 0 or > 50) throw new DomainException("A promotion gives between 1% and 50% off.");

        Code = code.Trim().ToUpperInvariant();
        PercentOff = percentOff;
        Threshold = subtotalOver;
        Audience = audience;
        Eligibility = new SubtotalOver(subtotalOver).And(audience.For<PromotionCandidate>(candidate => candidate.Customer));
    }

    public string Code { get; }
    public decimal PercentOff { get; }
    public Money Threshold { get; }
    public Specification<Customer> Audience { get; }
    public Specification<PromotionCandidate> Eligibility { get; }

    public bool AppliesTo(PromotionCandidate candidate) => Eligibility.IsSatisfiedBy(candidate);

    public string Label => $"Promotion {Code}";
}

/// <summary>
/// The campaigns ShopFlow runs right now. Defined in code for this lab — Lab 36 (capstone) moves them to a store so
/// Marketing can edit them without a deployment.
/// </summary>
public static class PromotionCatalog
{
    /// <summary>Ticket SF-2301 (Mai): 10% off an order over 500k for VIP members OR first-time buyers.</summary>
    public static readonly Promotion WelcomeVip =
        new("WELCOME-VIP", 10m, Money.Vnd(500_000m), new IsVipMember().Or(new IsFirstTimeBuyer()));

    public static readonly IReadOnlyList<Promotion> Running = [WelcomeVip];

    public static Promotion? Find(string code) =>
        Running.FirstOrDefault(p => string.Equals(p.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
}

public static class PromotionErrors
{
    public static Error NotFound(string code) => Error.NotFound("promotion.not_found", $"There is no running promotion '{code}'.");
}
