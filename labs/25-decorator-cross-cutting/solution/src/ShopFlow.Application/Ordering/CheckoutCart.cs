using FluentValidation;
using ShopFlow.Application.Abstractions;
using ShopFlow.Domain.Carts;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.Ordering.Promotions;
using ShopFlow.Domain.Ordering.Shipping;

namespace ShopFlow.Application.Ordering;

/// <param name="Carrier">Lab 22: "ecopost" (default), "fastlane", "citynow"…</param>
/// <param name="Zone">Lab 22: Urban (default), Suburban, Remote.</param>
/// <param name="CouponCodes">
/// Lab 24: several coupons may stack (one per kind). Added NEXT TO <paramref name="CouponCode"/>, not instead of it:
/// an additive change keeps every v1 client working (Lab 19). Both are merged.
/// </param>
public sealed record CheckoutCartCommand(Guid CustomerId, string? CouponCode = null, string? Carrier = null, string? Zone = null,
    IReadOnlyList<string>? CouponCodes = null) : ICommand<Result<Guid>>
{
    public IReadOnlyList<string> AllCouponCodes() =>
        new[] { CouponCode }.Concat(CouponCodes ?? [])
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}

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
    ShippingCarriers carriers,
    UnpaidOrdersPolicy unpaidOrders,
    TimeProvider clock,
    IUnitOfWork unitOfWork) : ICommandHandler<CheckoutCartCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(CheckoutCartCommand command, CancellationToken ct = default)
    {
        var customerId = new CustomerId(command.CustomerId);
        var customer = await customers.GetAsync(customerId, ct);
        if (customer is null) return CustomerErrors.NotFound;

        var delivery = carriers.Choose(command.Carrier, command.Zone);   // Lab 22: refuse an unknown carrier first
        if (delivery.IsFailure) return delivery.Error;

        var cart = await carts.GetForCustomerAsync(customerId, ct);
        if (cart is null) return CartErrors.Empty;

        var found = new List<Coupon>();
        foreach (var code in command.AllCouponCodes())
        {
            var coupon = await coupons.FindAsync(code, ct);
            if (coupon is null) return OrderErrors.CouponUnknown(code);
            found.Add(coupon);   // whether they may stack is a DOMAIN rule (CouponRules), not checked here
        }

        var mayOrder = unpaidOrders.CheckCustomerMayPlaceAnother(await orders.CountAwaitingPaymentAsync(customerId, ct));
        if (mayOrder.IsFailure) return mayOrder.Error;

        var prices = await catalog.GetCurrentPricesAsync(cart.Items.Select(i => i.Sku), ct);
        var checkout = cart.Checkout(customer.Email, prices);
        if (checkout.IsFailure) return checkout.Error;

        var order = checkout.Value;
        // Lab 23: the running promotions are offered; each one's specification decides whether it applies to this customer.
        var placed = order.Place(pricing, customer, found, DateOnly.FromDateTime(clock.GetLocalNow().DateTime), delivery.Value,
            PromotionCatalog.Running);
        if (placed.IsFailure) return placed.Error;

        await orders.AddAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);   // commit, then dispatch the recorded events (Lab 16)
        return order.Id.Value;
    }
}

public sealed class CheckoutCartCommandValidator : AbstractValidator<CheckoutCartCommand>
{
    public CheckoutCartCommandValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.CouponCode).MaximumLength(30);
        RuleForEach(c => c.CouponCodes).NotEmpty().MaximumLength(30);
        RuleFor(c => c.CouponCodes).Must(codes => codes!.Count <= 5).When(c => c.CouponCodes is not null)
            .WithMessage("At most 5 coupon codes.");
        RuleFor(c => c.Carrier).MaximumLength(30);
        RuleFor(c => c.Zone).Must(ShippingCarriers.IsZone!).When(c => c.Zone is not null)
            .WithMessage($"Zone must be one of: {string.Join(", ", Enum.GetNames<ShippingZone>())}.");
    }
}
