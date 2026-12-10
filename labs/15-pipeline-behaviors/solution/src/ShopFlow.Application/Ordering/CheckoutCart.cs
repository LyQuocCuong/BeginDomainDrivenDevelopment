using FluentValidation;
using ShopFlow.Application.Abstractions;
using ShopFlow.Domain.Carts;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record CheckoutCartCommand(Guid CustomerId, string? CouponCode = null) : ICommand<Result<Guid>>;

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
    IDomainEventDispatcher events) : ICommandHandler<CheckoutCartCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(CheckoutCartCommand command, CancellationToken ct = default)
    {
        var customerId = new CustomerId(command.CustomerId);
        var customer = await customers.GetAsync(customerId, ct);
        if (customer is null) return CustomerErrors.NotFound;

        var cart = await carts.GetForCustomerAsync(customerId, ct);
        if (cart is null) return CartErrors.Empty;

        Coupon? coupon = null;
        if (command.CouponCode is not null)
        {
            coupon = await coupons.FindAsync(command.CouponCode, ct);
            if (coupon is null) return OrderErrors.CouponUnknown(command.CouponCode);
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

public sealed class CheckoutCartCommandValidator : AbstractValidator<CheckoutCartCommand>
{
    public CheckoutCartCommandValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.CouponCode).MaximumLength(30);
    }
}
