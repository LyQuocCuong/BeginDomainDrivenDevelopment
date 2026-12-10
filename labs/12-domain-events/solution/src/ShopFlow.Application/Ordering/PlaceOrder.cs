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
    public async Task<Guid> HandleAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        var customer = await customers.GetAsync(new CustomerId(command.CustomerId), ct)
                       ?? throw new DomainException("Unknown customer.");
        var coupon = command.CouponCode is null
            ? null
            : await coupons.FindAsync(command.CouponCode, ct) ?? throw new DomainException($"Unknown coupon {command.CouponCode}.");

        unpaidOrders.EnsureCustomerMayPlaceAnother(await orders.CountAwaitingPaymentAsync(customer.Id, ct));

        var order = Order.StartCheckout(customer.Id, customer.Email);
        foreach (var line in command.Lines)
            order.AddLine(new Sku(line.Sku), new Quantity(line.Quantity), Money.Vnd(line.UnitPrice));
        order.Place(pricing, customer.Tier, coupon, DateOnly.FromDateTime(clock.GetLocalNow().DateTime));

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);   // only after a successful save
        return order.Id.Value;
    }
}
