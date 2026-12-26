using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>
/// Lab 28 — which of Ordering's domain events other modules hear about, and in which PUBLIC shape. Called by the unit of
/// work BEFORE the commit, so the integration events land in the outbox in the same transaction as the order
/// (Lab 29: Wolverine's outbox, wolverine."wolverine_outgoing_envelopes").
/// Lab 27 did this in domain-event handlers AFTER the commit and handed the events straight to the bus: a crash, or a
/// failing subscriber, between the commit and the publish lost the event for good (the dual-write problem).
/// </summary>
public sealed class OrderingIntegrationEvents(TimeProvider? clock = null) : IntegrationEventMapper(clock)
{
    protected override object? Map(IDomainEvent domainEvent, DateTimeOffset now) => domainEvent switch
    {
        OrderPlaced placed => new OrderPlacedIntegrationEvent(
            Guid.CreateVersion7(now), placed.OrderId.Value, placed.CustomerId.Value, Items(placed.Lines), now),
        // Lab 37: to the other modules an imported order is an order like any other — stock must be held for it.
        MarketplaceOrderImported imported => new OrderPlacedIntegrationEvent(
            Guid.CreateVersion7(now), imported.OrderId.Value, imported.CustomerId.Value, Items(imported.Lines), now),
        OrderPaid paid => new OrderPaidIntegrationEvent(Guid.CreateVersion7(now), paid.OrderId.Value, now,
            paid.CustomerId.Value, paid.AmountPaid.Amount, paid.AmountPaid.Currency.Code),
        OrderRefunded refunded => new OrderRefundedIntegrationEvent(Guid.CreateVersion7(now), refunded.OrderId.Value,
            refunded.CustomerId.Value, refunded.Amount.Amount, refunded.Amount.Currency.Code, now),
        OrderCancelled cancelled => new OrderCancelledIntegrationEvent(
            Guid.CreateVersion7(now), cancelled.OrderId.Value, Items(cancelled.Lines), now),
        _ => null,   // OrderShipped, CustomerRegistered…: nobody outside Ordering needs them (yet)
    };

    private static List<OrderedItem> Items(IEnumerable<OrderLine> lines) =>
        lines.Select(line => new OrderedItem(line.Sku.Value, line.Quantity.Value)).ToList();
}
