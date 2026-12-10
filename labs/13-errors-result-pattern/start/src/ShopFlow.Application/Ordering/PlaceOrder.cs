using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Application.Ordering;

public sealed record PlaceOrderLine(string Sku, int Quantity, decimal UnitPrice);

public sealed record PlaceOrderCommand(Guid CustomerId, IReadOnlyList<PlaceOrderLine> Lines, string? CouponCode = null);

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
    PricingService pricing,
    UnpaidOrdersPolicy unpaidOrders,
    TimeProvider clock,
    IDomainEventDispatcher events)
{
    public async Task<Result<Guid>> HandleAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        var customer = await customers.GetAsync(new CustomerId(command.CustomerId), ct);
        if (customer is null) throw new DomainException(CustomerErrors.NotFound.Message); // TODO Lab 13: return the error instead of throwing

        Coupon? coupon = null;
        if (command.CouponCode is not null)
        {
            coupon = await coupons.FindAsync(command.CouponCode, ct);
            if (coupon is null) throw new DomainException(OrderErrors.CouponUnknown(command.CouponCode).Message); // TODO Lab 13: return the error instead of throwing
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

        var placed = order.Place(pricing, customer.Tier, coupon, DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
        if (placed.IsFailure) return placed.Error;

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);   // only after a successful save
        return order.Id.Value;
    }
}
