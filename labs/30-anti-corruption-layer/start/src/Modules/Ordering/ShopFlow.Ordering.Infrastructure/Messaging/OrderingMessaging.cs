using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Ordering.Contracts;
using Wolverine;
using Wolverine.RabbitMQ;

namespace ShopFlow.Ordering.Infrastructure.Messaging;

/// <summary>
/// Lab 29 — what the Ordering module PUBLISHES, and where. Ordering knows its own exchange, never who listens: Inventory
/// (or Shipping, Analytics…) binds its own queue to <see cref="OrderingTopology.EventsExchange"/>.
/// Without RabbitMQ there is no route here: Wolverine then delivers to the in-process handlers through local queues.
/// </summary>
public static class OrderingMessaging
{
    public static WolverineOptions PublishOrderingEvents(this WolverineOptions opts, MessagingSettings settings)
    {
        if (settings.UsesRabbitMq)
        {
            opts.PublishMessage<OrderPlacedIntegrationEvent>().ToRabbitExchange(OrderingTopology.EventsExchange);
            opts.PublishMessage<OrderCancelledIntegrationEvent>().ToRabbitExchange(OrderingTopology.EventsExchange);
        }
        return opts;
    }
}
