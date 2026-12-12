using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering.Promotions;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering.Discounts;

/// <summary>Everything a discount rule may look at. The coupons are already found (Application) but not yet checked.</summary>
public sealed record DiscountRequest(
    Money Subtotal, Customer Customer, IReadOnlyList<Coupon> Coupons, IReadOnlyList<Promotion> Promotions, DateOnly Today);

public sealed record AppliedDiscount(string Reason, Money Amount);

/// <summary>
/// The running total of a discount calculation, passed from handler to handler. Immutable: each step returns a new
/// state, so a test can look at the state after any step, and no handler can change what an earlier one decided.
/// </summary>
public sealed record DiscountState(Money Subtotal, Money Discount, IReadOnlyList<AppliedDiscount> Applied, Money? CappedFrom = null)
{
    public static DiscountState Start(Money subtotal) => new(subtotal, Money.Zero(subtotal.Currency), []);

    /// <summary>What is left to pay for the goods — percentages apply to THIS, not to the original subtotal.</summary>
    public Money Remaining => Subtotal - Discount;

    /// <summary>Adds a discount, never more than what is left (an amount-off coupon cannot make the goods negative).</summary>
    public DiscountState Add(string reason, Money amount)
    {
        var granted = amount > Remaining ? Remaining : amount;
        return granted.Amount == 0m
            ? this
            : this with { Discount = Discount + granted, Applied = [.. Applied, new AppliedDiscount(reason, granted)] };
    }

    public DiscountState CapAt(Money maximum) => Discount > maximum ? this with { Discount = maximum, CappedFrom = Discount } : this;

    /// <summary>"Gold member 5% + Promotion WELCOME-VIP + Coupon GIAM100K", plus ", capped at 50%" when the cap cut it.</summary>
    public string? Reason(decimal capRate) =>
        Applied.Count == 0
            ? null
            : string.Join(" + ", Applied.Select(a => a.Reason)) + (CappedFrom is null ? "" : $", capped at {capRate * 100:0.##}%");
}

/// <summary>
/// Lab 24 — CHAIN OF RESPONSIBILITY. Each handler does its own part and then DECIDES whether to pass the request on
/// (<see cref="Next"/>) or to stop the chain — <see cref="CouponRules"/> stops it with an error. The handlers do not
/// know each other: the ORDER is decided in one place, <see cref="DiscountChain.Standard"/>.
/// </summary>
public abstract class DiscountHandler
{
    private DiscountHandler? _next;

    /// <summary>The handler this one passes to (read-only: lets a test check the order of a chain).</summary>
    public DiscountHandler? Successor => _next;

    public abstract Result<DiscountState> Handle(DiscountRequest request, DiscountState state);

    /// <summary>Pass on. A handler that forgets to call this silently skips every handler after it.</summary>
    protected Result<DiscountState> Next(DiscountRequest request, DiscountState state) =>
        _next is null ? state : _next.Handle(request, state);

    internal DiscountHandler LinkTo(DiscountHandler next)
    {
        if (_next is not null) throw new InvalidOperationException($"{GetType().Name} is already linked: build a new chain.");
        _next = next;
        return next;
    }
}

/// <summary>Rejects the whole order when a coupon is not usable. It is first, so nothing is discounted for nothing.</summary>
public sealed class CouponRules : DiscountHandler
{
    public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state)
    {
        foreach (var coupon in request.Coupons)
        {
            if (coupon.IsExpiredOn(request.Today)) return OrderErrors.CouponExpired(coupon);
            if (request.Subtotal < coupon.MinimumSubtotal) return OrderErrors.CouponMinimumNotReached(coupon);
        }

        // TODO Lab 24: one coupon PER KIND — two percentage coupons (or two amount coupons) → stop the chain with
        // OrderErrors.CouponsOfSameKind(kind). Hint: group the coupons by Kind.

        return Next(request, state);
    }
}

public sealed class MemberDiscount : DiscountHandler
{
    public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state)
    {
        var tier = request.Customer.Tier;
        var next = tier.HasDiscount ? state.Add(tier.DiscountLabel, state.Remaining * tier.DiscountRate) : state;
        return Next(request, next);
    }
}

/// <summary>At most ONE running promotion per order — the best one the customer is eligible for (Lab 23 specifications).</summary>
public sealed class PromotionDiscount : DiscountHandler
{
    public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state)
    {
        var candidate = new PromotionCandidate(request.Customer, request.Subtotal);
        var best = request.Promotions.Where(p => p.AppliesTo(candidate)).MaxBy(p => p.PercentOff);
        var next = best is null ? state : state.Add(best.Label, state.Remaining * (best.PercentOff / 100m));
        return Next(request, next);
    }
}

public sealed class PercentCouponDiscount : DiscountHandler
{
    public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state)
    {
        var coupon = request.Coupons.SingleOrDefault(c => c.Kind == CouponKind.PercentOff);
        var next = coupon is null ? state : state.Add(coupon.Label, state.Remaining * (coupon.PercentOff / 100m));
        return Next(request, next);
    }
}

public sealed class AmountCouponDiscount : DiscountHandler
{
    public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state)
    {
        // TODO Lab 24: the amount-off coupon (if any) takes its AmountOff from what is left — state.Add(label, amount)
        // already refuses to go below zero. Then pass on.
        return Next(request, state);
    }
}

/// <summary>The total discount never exceeds <c>rate</c> of the subtotal (finance: 50%). Last, so it sees everything.</summary>
public sealed class DiscountCap(decimal rate) : DiscountHandler
{
    public decimal Rate { get; } = rate;

    // TODO Lab 24: never more than Rate × subtotal off (DiscountState.CapAt). Then pass on (there may be a next one).
    public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state) =>
        Next(request, state);
}

/// <summary>
/// The ORDER of the discounts is a business rule (ticket SF-2401, agreed with finance — see the glossary,
/// "Discount order"): check the coupons, then percentages from the most "permanent" to the most "occasional"
/// (tier → promotion → percentage coupon), each on what is left; THEN the fixed amount; THEN the cap.
/// Swapping two lines here changes what customers pay — DiscountContractTests pins every total.
/// </summary>
public static class DiscountChain
{
    public const decimal MaximumDiscountRate = 0.5m;

    public static readonly DiscountHandler Standard = Of(
        new CouponRules(),
        new MemberDiscount(),
        new PromotionDiscount(),
        new PercentCouponDiscount(),
        new AmountCouponDiscount(),
        new DiscountCap(MaximumDiscountRate));

    /// <summary>Links the handlers in the given order and returns the first one.</summary>
    public static DiscountHandler Of(params DiscountHandler[] handlers)
    {
        if (handlers.Length == 0) throw new ArgumentException("A chain needs at least one handler.", nameof(handlers));
        for (var i = 0; i < handlers.Length - 1; i++) handlers[i].LinkTo(handlers[i + 1]);
        return handlers[0];
    }
}
