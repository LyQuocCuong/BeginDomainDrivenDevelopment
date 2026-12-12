using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering.Shipping;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// DOMAIN SERVICE. The price of an order depends on the order (subtotal), the customer (tier), a coupon and — since
/// Lab 22 — the carrier the customer chose. None of them should own a rule about the others, so the rule lives here:
/// <list type="bullet">
///   <item>Member discount comes from the tier itself (<see cref="MembershipTier.DiscountRate"/>).</item>
///   <item>A coupon applies only before its expiry date and above its minimum subtotal.</item>
///   <item>Discounts do NOT stack: the customer gets the better of member discount and coupon.</item>
///   <item>Shipping is priced by the chosen carrier's strategy (<see cref="IShippingFeeStrategy"/>) on the discounted
///         subtotal. No delivery given → <see cref="Delivery.Standard"/> (EcoPost, city).</item>
/// </list>
/// Stateless and PURE: everything it needs is passed in (no repository, no clock).
/// Lab 22: no switch on tier or carrier is left in this class — compare with the README's "before".
/// </summary>
public sealed class PricingService
{
    public Result<PriceQuote> Quote(Order order, MembershipTier tier, Coupon? coupon, DateOnly today, Delivery? delivery = null)
    {
        var subtotal = order.TotalAmount;

        // TODO Lab 22: the tier KNOWS its discount — replace this switch by tier.DiscountRate / tier.DiscountLabel
        //   (hint: tier.HasDiscount). As long as it stays, every new tier needs an edit here too.
        var (discount, reason) = tier.Name switch
        {
            "Gold" => (subtotal * 0.05m, "Gold member 5%"),
            "Silver" => (subtotal * 0.03m, "Silver member 3%"),
            _ => (Money.Zero(subtotal.Currency), (string?)null),
        };

        if (coupon is not null)
        {
            if (coupon.IsExpiredOn(today)) return OrderErrors.CouponExpired(coupon);
            if (subtotal < coupon.MinimumSubtotal) return OrderErrors.CouponMinimumNotReached(coupon);

            var couponDiscount = subtotal * (coupon.PercentOff / 100m);
            if (couponDiscount > discount)
                (discount, reason) = (couponDiscount, $"Coupon {coupon.Code}");
        }

        delivery ??= Delivery.Standard;
        var shipping = delivery.Carrier.Quote(new ShippingRequest(subtotal - discount, delivery.Zone, tier));
        if (shipping.IsFailure) return shipping.Error;

        return new PriceQuote(subtotal, discount, shipping.Value.Fee, reason);
    }
}
