using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Orders;

// Lab 27: domain events stay INSIDE the module; integration events are what other modules may see. These handlers
// translate one into the other after the order was committed (domain events are dispatched after the commit, Lab 16),
// then hand them to the bus. Ordering does not know who listens — today Inventory, tomorrow Shipping or Analytics.

public sealed class PublishOrderPlaced(IOrderRepository orders, IIntegrationEventBus bus, TimeProvider clock)
    : IDomainEventHandler<OrderPlaced>
{
    public async Task HandleAsync(OrderPlaced placed, CancellationToken ct = default)
    {
        // TODO Lab 27: load the order (the domain event carries ids only), then publish an OrderPlacedIntegrationEvent
        // (new event id, order id, customer id, its lines as OrderedItem, clock.GetUtcNow()) on the bus.
        await Task.CompletedTask;
        _ = (orders, bus, clock, placed);
    }

    internal static IReadOnlyList<OrderedItem> Items(Order order) =>
        order.Lines.Select(line => new OrderedItem(line.Sku.Value, line.Quantity.Value)).ToList();
}

public sealed class PublishOrderCancelled(IOrderRepository orders, IIntegrationEventBus bus, TimeProvider clock)
    : IDomainEventHandler<OrderCancelled>
{
    public async Task HandleAsync(OrderCancelled cancelled, CancellationToken ct = default)
    {
        // TODO Lab 27: the same for OrderCancelledIntegrationEvent, so that Inventory releases the stock.
        await Task.CompletedTask;
        _ = (orders, bus, clock, cancelled);
    }
}
