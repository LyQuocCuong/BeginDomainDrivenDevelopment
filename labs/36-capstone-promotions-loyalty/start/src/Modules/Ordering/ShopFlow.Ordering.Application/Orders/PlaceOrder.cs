using ShopFlow.Inventory.Contracts;
using ShopFlow.Ordering.Application.Abstractions;
using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Orders;

public sealed record PlaceOrderLine(string Sku, int Quantity, decimal UnitPrice);

public sealed record PlaceOrderCommand(Guid CustomerId, IReadOnlyList<PlaceOrderLine> Lines, string? CouponCode = null)
    : ICommand<Result<Guid>>;

/// <summary>
/// APPLICATION SERVICE: orchestrates the use case and holds NO business rule.
///   1. fetch what the domain needs (customer, coupon, unpaid-order count, today) — all I/O happens here, at the edge;
///   2. let the domain decide (UnpaidOrdersPolicy, Order + PricingService);
///   3. persist.
/// Compare with the Break &amp; Fix in the README, where pricing leaks into this class.
/// Lab 13: every EXPECTED refusal comes back as a Result (unknown customer, too many unpaid orders, expired coupon…);
/// the handler stops at the first failure and never saves or dispatches anything in that case.
/// </summary>
public sealed class PlaceOrderHandler(
    IOrderRepository orders,
    ICustomerRepository customers,
    ICouponRepository coupons,
    IPromotionRepository promotions,
    IInventoryModule inventory,
    PricingService pricing,
    UnpaidOrdersPolicy unpaidOrders,
    TimeProvider clock,
    IUnitOfWork unitOfWork) : ICommandHandler<PlaceOrderCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        var customer = await customers.GetAsync(new CustomerId(command.CustomerId), ct);
        if (customer is null) return CustomerErrors.NotFound;

        Coupon? coupon = null;
        if (command.CouponCode is not null)
        {
            coupon = await coupons.FindAsync(command.CouponCode, ct);
            if (coupon is null) return OrderErrors.CouponUnknown(command.CouponCode);
        }

        var mayOrder = unpaidOrders.CheckCustomerMayPlaceAnother(await orders.CountAwaitingPaymentAsync(customer.Id, ct));
        if (mayOrder.IsFailure) return mayOrder.Error;

        var order = Order.StartCheckout(customer.Id, customer.Email);
        foreach (var line in command.Lines)
        {
            // Malformed input (quantity 0, bad SKU) is still an exception from the value objects:
            // the client should never send it — Lab 15 validates it before it reaches the domain.
            var added = order.AddLine(new Sku(line.Sku), new Quantity(line.Quantity), Money.Vnd(line.UnitPrice));
            if (added.IsFailure) return added.Error;
        }

        var inStock = await inventory.EnsureInStockAsync(order, ct);   // Lab 27
        if (inStock.IsFailure) return inStock.Error;

        var now = clock.GetLocalNow();
        var running = (await promotions.ListActiveAsync(ct)).Where(p => p.IsRunningAt(now)).ToList();   // Lab 36
        var placed = order.Place(pricing, customer, coupon is null ? [] : [coupon], now, promotions: running);
        if (placed.IsFailure) return placed.Error;

        await orders.AddAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);   // commit, then dispatch the recorded events (Lab 16)
        return order.Id.Value;
    }
}

/// <summary>
/// Lab 15: is the request well-formed? Formats come from the value objects themselves (Sku.IsValid…), so the rule
/// exists once; the VO constructor stays the last line of defence.
/// </summary>
public sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.Lines).NotEmpty().WithMessage("An order needs at least one line.");
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Sku).Must(Sku.IsValid).WithMessage("'{PropertyValue}' is not a valid SKU.");
            line.RuleFor(l => l.Quantity).Must(Quantity.IsValid).WithMessage($"Quantity must be between 1 and {Quantity.Max}.");
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0m);
        });
        RuleFor(c => c.CouponCode).MaximumLength(30);
    }
}
