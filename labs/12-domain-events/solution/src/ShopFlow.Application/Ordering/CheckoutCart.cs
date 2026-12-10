using ShopFlow.Domain.Carts;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record CheckoutCartCommand(Guid CustomerId, string? CouponCode = null);

/// <summary>
/// The storefront's real checkout: the ORDER IS CREATED BY A FACTORY (Cart.Checkout) from the cart and TODAY'S
/// catalog prices — unlike PlaceOrderCommand (back-office), the client never sends a price.
/// </summary>
public sealed class CheckoutCartHandler(
    ICartRepository carts,
    ICustomerRepository customers,
    ICatalogPrices catalog,
    ICouponRepository coupons,
    IOrderRepository orders,
    PricingService pricing,
    UnpaidOrdersPolicy unpaidOrders,
    TimeProvider clock,
    IDomainEventDispatcher events)
{
    public async Task<Guid> HandleAsync(CheckoutCartCommand command, CancellationToken ct = default)
    {
        var customerId = new CustomerId(command.CustomerId);
        var customer = await customers.GetAsync(customerId, ct) ?? throw new DomainException("Unknown customer.");
        var cart = await carts.GetForCustomerAsync(customerId, ct) ?? throw new DomainException("An empty cart cannot be checked out.");
        var coupon = command.CouponCode is null
            ? null
            : await coupons.FindAsync(command.CouponCode, ct) ?? throw new DomainException($"Unknown coupon {command.CouponCode}.");
        var prices = await catalog.GetCurrentPricesAsync(cart.Items.Select(i => i.Sku), ct);

        unpaidOrders.EnsureCustomerMayPlaceAnother(await orders.CountAwaitingPaymentAsync(customerId, ct));

        var order = cart.Checkout(customer.Email, prices);
        order.Place(pricing, customer.Tier, coupon, DateOnly.FromDateTime(clock.GetLocalNow().DateTime));

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);   // only after a successful save
        return order.Id.Value;
    }
}
