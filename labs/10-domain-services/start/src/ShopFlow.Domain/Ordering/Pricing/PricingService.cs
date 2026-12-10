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

    // TODO Lab 10: implement the four rules in the summary above.
    //   1. subtotal = order.TotalAmount
    //   2. member discount by tier (Gold 5%, Silver 3%, Regular none) — Money * decimal
    //   3. coupon: expired (coupon.IsExpiredOn(today)) or under coupon.MinimumSubtotal → DomainException;
    //      otherwise subtotal * PercentOff / 100. Keep the BETTER of member discount and coupon (no stacking),
    //      with a reason: "Gold member 5%", "Silver member 3%" or $"Coupon {coupon.Code}".
    //   4. shipping: StandardShippingFee, or free when (subtotal - discount) >= FreeShippingThreshold.
    public PriceQuote Quote(Order order, CustomerTier tier, Coupon? coupon, DateOnly today) =>
        throw new NotImplementedException("TODO Lab 10");
}
