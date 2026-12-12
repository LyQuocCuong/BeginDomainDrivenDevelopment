using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering.Promotions;
using ShopFlow.Domain.Ordering.Shipping;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// DOMAIN SERVICE. The price of an order depends on the order (subtotal), the customer (tier and — since Lab 23 — her
/// history), a coupon, the running promotions and the carrier she chose (Lab 22). None of them should own a rule about
/// the others, so the rule lives here:
/// <list type="bullet">
///   <item>Member discount comes from the tier itself (<see cref="MembershipTier.DiscountRate"/>).</item>
///   <item>A coupon applies only before its expiry date and above its minimum subtotal.</item>
///   <item>A promotion applies when its SPECIFICATION is satisfied (<see cref="Promotion.Eligibility"/>, Lab 23) —
///         PricingService does not know what the rule says, only how to ask.</item>
///   <item>Discounts do NOT stack: the customer gets the best of member discount, coupon and promotions
///         (Lab 24 lets some of them stack).</item>
///   <item>Shipping is priced by the chosen carrier's strategy (<see cref="IShippingFeeStrategy"/>) on the discounted
///         subtotal. No delivery given → <see cref="Delivery.Standard"/> (EcoPost, city).</item>
/// </list>
/// Stateless and PURE: everything it needs is passed in (no repository, no clock).
/// Lab 22: no switch on tier or carrier is left in this class — compare with the README's "before".
/// </summary>
public sealed class PricingService
{
    public Result<PriceQuote> Quote(Order order, Customer customer, Coupon? coupon, DateOnly today, Delivery? delivery = null,
        IEnumerable<Promotion>? promotions = null)
    {
        var subtotal = order.TotalAmount;
        var tier = customer.Tier;

        var (discount, reason) = tier.HasDiscount
            ? (subtotal * tier.DiscountRate, tier.DiscountLabel)
            : (Money.Zero(subtotal.Currency), (string?)null);

        if (coupon is not null)
        {
            if (coupon.IsExpiredOn(today)) return OrderErrors.CouponExpired(coupon);
            if (subtotal < coupon.MinimumSubtotal) return OrderErrors.CouponMinimumNotReached(coupon);

            var couponDiscount = subtotal * (coupon.PercentOff / 100m);
            if (couponDiscount > discount)
                (discount, reason) = (couponDiscount, $"Coupon {coupon.Code}");
        }

        var candidate = new PromotionCandidate(customer, subtotal);
        foreach (var promotion in promotions ?? [])
        {
            if (!promotion.AppliesTo(candidate)) continue;

            var promotionDiscount = subtotal * (promotion.PercentOff / 100m);
            if (promotionDiscount > discount)
                (discount, reason) = (promotionDiscount, promotion.Label);
        }

        delivery ??= Delivery.Standard;
        var shipping = delivery.Carrier.Quote(new ShippingRequest(subtotal - discount, delivery.Zone, tier));
        if (shipping.IsFailure) return shipping.Error;

        return new PriceQuote(subtotal, discount, shipping.Value.Fee, reason);
    }
}
