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
    public async Task<Result<Guid>> HandleAsync(CheckoutCartCommand command, CancellationToken ct = default)
    {
        var customerId = new CustomerId(command.CustomerId);
        var customer = await customers.GetAsync(customerId, ct);
        if (customer is null) throw new DomainException(CustomerErrors.NotFound.Message); // TODO Lab 13: return the error instead of throwing

        var cart = await carts.GetForCustomerAsync(customerId, ct);
        if (cart is null) throw new DomainException(CartErrors.Empty.Message); // TODO Lab 13: return the error instead of throwing

        Coupon? coupon = null;
        if (command.CouponCode is not null)
        {
            coupon = await coupons.FindAsync(command.CouponCode, ct);
            if (coupon is null) throw new DomainException(OrderErrors.CouponUnknown(command.CouponCode).Message); // TODO Lab 13: return the error instead of throwing
        }

        var mayOrder = unpaidOrders.CheckCustomerMayPlaceAnother(await orders.CountAwaitingPaymentAsync(customerId, ct));
        if (mayOrder.IsFailure) return mayOrder.Error;

        var prices = await catalog.GetCurrentPricesAsync(cart.Items.Select(i => i.Sku), ct);
        var checkout = cart.Checkout(customer.Email, prices);
        if (checkout.IsFailure) return checkout.Error;

        var order = checkout.Value;
        var placed = order.Place(pricing, customer.Tier, coupon, DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
        if (placed.IsFailure) return placed.Error;

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);   // only after a successful save
        return order.Id.Value;
    }
}
