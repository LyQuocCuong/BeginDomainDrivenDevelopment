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
        // The domain event carries ids only; the contract must be self-contained, so the lines are read here.
        var order = await orders.GetAsync(placed.OrderId, ct)
                    ?? throw new InvalidOperationException($"Order {placed.OrderId.Value} was placed but cannot be found.");

        await bus.PublishAsync(new OrderPlacedIntegrationEvent(
            Guid.CreateVersion7(), order.Id.Value, order.CustomerId.Value, Items(order), clock.GetUtcNow()), ct);
    }

    internal static IReadOnlyList<OrderedItem> Items(Order order) =>
        order.Lines.Select(line => new OrderedItem(line.Sku.Value, line.Quantity.Value)).ToList();
}

public sealed class PublishOrderCancelled(IOrderRepository orders, IIntegrationEventBus bus, TimeProvider clock)
    : IDomainEventHandler<OrderCancelled>
{
    public async Task HandleAsync(OrderCancelled cancelled, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(cancelled.OrderId, ct)
                    ?? throw new InvalidOperationException($"Order {cancelled.OrderId.Value} was cancelled but cannot be found.");

        await bus.PublishAsync(new OrderCancelledIntegrationEvent(
            Guid.CreateVersion7(), order.Id.Value, PublishOrderPlaced.Items(order), clock.GetUtcNow()), ct);
    }
}
