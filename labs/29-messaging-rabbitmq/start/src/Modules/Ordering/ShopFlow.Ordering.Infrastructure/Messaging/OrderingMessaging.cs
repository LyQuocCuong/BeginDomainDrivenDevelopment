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
        // TODO Lab 29: with RabbitMQ, publish OrderPlacedIntegrationEvent and OrderCancelledIntegrationEvent to the
        // exchange OrderingTopology.EventsExchange: opts.PublishMessage<T>().ToRabbitExchange(...).
        _ = (settings, typeof(OrderPlacedIntegrationEvent), typeof(RabbitMqTransportExtensions));
        return opts;
    }
}
