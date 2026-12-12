using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.Ordering.Discounts;
using ShopFlow.Domain.Ordering.Promotions;

namespace ShopFlow.Domain.Tests.Ordering.Discounts;

/// <summary>
/// Lab 24 — three designs for the SAME stacking rules, so DiscountContractTests can run one table against each:
/// <list type="number">
///   <item><see cref="ChainCalculator"/> — Chain of Responsibility, the production code (DiscountChain.Standard);</item>
///   <item><see cref="PipelineCalculator"/> — a list of steps that ALL run, in order;</item>
///   <item><see cref="RulesEngineCalculator"/> — rules as data: priority, a condition, an action, a stop flag.</item>
/// </list>
/// They share DiscountState (the arithmetic of one discount); what differs is WHO decides what runs next.
/// </summary>
public interface IDiscountCalculator
{
    Result<DiscountState> Calculate(DiscountRequest request);
}

public sealed class ChainCalculator : IDiscountCalculator
{
    public Result<DiscountState> Calculate(DiscountRequest request) =>
        DiscountChain.Standard.Handle(request, DiscountState.Start(request.Subtotal));
}

/// <summary>
/// PIPELINE: every step runs, in the order of the list; a failure ends it. Nobody "passes on" — the loop does.
/// Simpler than a chain when no step ever needs to skip the rest (true here, except for the coupon check).
/// </summary>
public sealed class PipelineCalculator : IDiscountCalculator
{
    private delegate Result<DiscountState> Step(DiscountRequest request, DiscountState state);

    private static readonly Step[] Steps =
    [
        CheckCoupons,
        (r, s) => r.Customer.Tier.HasDiscount ? s.Add(r.Customer.Tier.DiscountLabel, s.Remaining * r.Customer.Tier.DiscountRate) : s,
        (r, s) => BestPromotion(r) is { } p ? s.Add(p.Label, s.Remaining * (p.PercentOff / 100m)) : s,
        (r, s) => CouponOf(r, CouponKind.PercentOff) is { } c ? s.Add(c.Label, s.Remaining * (c.PercentOff / 100m)) : s,
        (r, s) => CouponOf(r, CouponKind.AmountOff) is { } c ? s.Add(c.Label, c.AmountOff!) : s,
        (r, s) => s.CapAt(r.Subtotal * DiscountChain.MaximumDiscountRate),
    ];

    public Result<DiscountState> Calculate(DiscountRequest request)
    {
        var state = DiscountState.Start(request.Subtotal);
        foreach (var step in Steps)
        {
            var next = step(request, state);
            if (next.IsFailure) return next.Error;
            state = next.Value;
        }
        return state;
    }

    internal static Result<DiscountState> CheckCoupons(DiscountRequest r, DiscountState s)
    {
        foreach (var coupon in r.Coupons)
        {
            if (coupon.IsExpiredOn(r.Today)) return OrderErrors.CouponExpired(coupon);
            if (r.Subtotal < coupon.MinimumSubtotal) return OrderErrors.CouponMinimumNotReached(coupon);
        }
        var twice = r.Coupons.GroupBy(c => c.Kind).FirstOrDefault(g => g.Count() > 1);
        return twice is null ? s : OrderErrors.CouponsOfSameKind(twice.Key);
    }

    internal static Promotion? BestPromotion(DiscountRequest r) =>
        r.Promotions.Where(p => p.AppliesTo(new PromotionCandidate(r.Customer, r.Subtotal))).MaxBy(p => p.PercentOff);

    internal static Coupon? CouponOf(DiscountRequest r, CouponKind kind) => r.Coupons.SingleOrDefault(c => c.Kind == kind);
}

/// <summary>
/// RULES ENGINE (hand-written): rules are DATA — sorted by <see cref="Rule.Priority"/>, each with a condition and an
/// action; <see cref="Rule.StopAfter"/> ends the evaluation. The order lives in numbers, not in the code's shape —
/// flexible (rules could come from a database), but a wrong priority is just as easy to type as a wrong line order.
/// </summary>
public sealed class RulesEngineCalculator : IDiscountCalculator
{
    public sealed record Rule(
        string Name, int Priority,
        Func<DiscountRequest, DiscountState, bool> When,
        Func<DiscountRequest, DiscountState, Result<DiscountState>> Then,
        bool StopAfter = false);

    // Deliberately NOT in execution order: the engine sorts by priority.
    // TODO Lab 24: give each rule its Priority (lower runs first) so the engine follows the glossary's
    // "Discount order" — today they are all 0, so they run as listed and the cap (StopAfter) ends everything at once.
    public static readonly IReadOnlyList<Rule> Rules =
    [
        new("cap 50%", 0, (_, _) => true, (r, s) => s.CapAt(r.Subtotal * DiscountChain.MaximumDiscountRate), StopAfter: true),
        new("amount coupon", 0, (r, _) => PipelineCalculator.CouponOf(r, CouponKind.AmountOff) is not null,
            (r, s) => { var c = PipelineCalculator.CouponOf(r, CouponKind.AmountOff)!; return s.Add(c.Label, c.AmountOff!); }),
        new("coupons are valid", 0, (r, _) => r.Coupons.Count > 0, PipelineCalculator.CheckCoupons),
        new("member discount", 0, (r, _) => r.Customer.Tier.HasDiscount,
            (r, s) => s.Add(r.Customer.Tier.DiscountLabel, s.Remaining * r.Customer.Tier.DiscountRate)),
        new("percentage coupon", 0, (r, _) => PipelineCalculator.CouponOf(r, CouponKind.PercentOff) is not null,
            (r, s) => { var c = PipelineCalculator.CouponOf(r, CouponKind.PercentOff)!; return s.Add(c.Label, s.Remaining * (c.PercentOff / 100m)); }),
        new("best promotion", 0, (r, _) => PipelineCalculator.BestPromotion(r) is not null,
            (r, s) => { var p = PipelineCalculator.BestPromotion(r)!; return s.Add(p.Label, s.Remaining * (p.PercentOff / 100m)); }),
    ];

    public Result<DiscountState> Calculate(DiscountRequest request)
    {
        var state = DiscountState.Start(request.Subtotal);
        foreach (var rule in Rules.OrderBy(rule => rule.Priority))
        {
            if (!rule.When(request, state)) continue;
            var next = rule.Then(request, state);
            if (next.IsFailure) return next.Error;
            state = next.Value;
            if (rule.StopAfter) break;
        }
        return state;
    }
}
