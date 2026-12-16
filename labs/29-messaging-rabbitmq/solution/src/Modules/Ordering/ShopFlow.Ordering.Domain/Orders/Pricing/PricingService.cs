using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders.Discounts;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.Ordering.Domain.Orders.Shipping;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// DOMAIN SERVICE. The price of an order depends on the order (subtotal), the customer (tier, history), the coupons,
/// the running promotions and the carrier she chose. None of them should own a rule about the others, so it lives here.
/// <list type="bullet">
///   <item>Lab 24: discounts STACK, in a fixed order, up to a cap — that is the job of <see cref="DiscountChain.Standard"/>
///         (Chain of Responsibility). PricingService does not know the steps, only how to start the chain.</item>
///   <item>Shipping is priced by the chosen carrier's strategy (Lab 22) on the DISCOUNTED subtotal.</item>
/// </list>
/// Stateless and PURE: everything it needs is passed in (no repository, no clock).
/// </summary>
public sealed class PricingService
{
    public Result<PriceQuote> Quote(Order order, Customer customer, IReadOnlyCollection<Coupon>? coupons, DateOnly today,
        Delivery? delivery = null, IEnumerable<Promotion>? promotions = null)
    {
        var subtotal = order.TotalAmount;

        var request = new DiscountRequest(subtotal, customer, [.. coupons ?? []], [.. promotions ?? []], today);
        var discounted = DiscountChain.Standard.Handle(request, DiscountState.Start(subtotal));
        if (discounted.IsFailure) return discounted.Error;
        var discount = discounted.Value;

        delivery ??= Delivery.Standard;
        var shipping = delivery.Carrier.Quote(new ShippingRequest(discount.Remaining, delivery.Zone, customer.Tier));
        if (shipping.IsFailure) return shipping.Error;

        return new PriceQuote(subtotal, discount.Discount, shipping.Value.Fee, discount.Reason(DiscountChain.MaximumDiscountRate));
    }
}
