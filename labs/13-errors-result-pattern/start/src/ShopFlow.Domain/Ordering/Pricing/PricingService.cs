using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// DOMAIN SERVICE. The price of an order depends on the order (subtotal), the customer (tier) and a coupon — three
/// different things, none of which should own a rule about the other two. So the rule lives here:
/// <list type="bullet">
///   <item>Silver members get 3% off, Gold members 5%.</item>
///   <item>A coupon applies only before its expiry date and above its minimum subtotal.</item>
///   <item>Discounts do NOT stack: the customer gets the better of member discount and coupon.</item>
///   <item>Shipping is 30,000 đ, free when the discounted subtotal reaches 500,000 đ.</item>
/// </list>
/// Stateless and PURE: everything it needs is passed in (no repository, no clock) — so it is trivially testable and
/// can safely be passed into the aggregate (Order.Place).
/// </summary>
public sealed class PricingService
{
    public static readonly Money StandardShippingFee = Money.Vnd(30_000m);
    public static readonly Money FreeShippingThreshold = Money.Vnd(500_000m);

    public Result<PriceQuote> Quote(Order order, CustomerTier tier, Coupon? coupon, DateOnly today)
    {
        var subtotal = order.TotalAmount;

        var (discount, reason) = MemberDiscount(subtotal, tier);
        if (coupon is not null)
        {
            if (coupon.IsExpiredOn(today)) throw new DomainException(OrderErrors.CouponExpired(coupon).Message); // TODO Lab 13: return the error instead of throwing
            if (subtotal < coupon.MinimumSubtotal) throw new DomainException(OrderErrors.CouponMinimumNotReached(coupon).Message); // TODO Lab 13: return the error instead of throwing

            var couponDiscount = subtotal * (coupon.PercentOff / 100m);
            if (couponDiscount > discount)
                (discount, reason) = (couponDiscount, $"Coupon {coupon.Code}");
        }

        var shipping = subtotal - discount >= FreeShippingThreshold ? Money.Zero(subtotal.Currency) : StandardShippingFee;
        return new PriceQuote(subtotal, discount, shipping, reason);
    }

    private static (Money Discount, string? Reason) MemberDiscount(Money subtotal, CustomerTier tier) => tier switch
    {
        CustomerTier.Gold => (subtotal * 0.05m, "Gold member 5%"),
        CustomerTier.Silver => (subtotal * 0.03m, "Silver member 3%"),
        _ => (Money.Zero(subtotal.Currency), null),
    };
}
