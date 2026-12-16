using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Inventory.Application;
using ShopFlow.Ordering.Contracts;
using Wolverine;
using Wolverine.RabbitMQ;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 29 — what the Inventory module LISTENS to. Inventory owns its queue and binds it to Ordering's exchange: Ordering
/// does not know Inventory exists. While Inventory is down, RabbitMQ keeps the messages in the queue.
/// </summary>
public static class InventoryMessaging
{
    /// <summary>Inventory's queue for Ordering's events — durable, survives a broker restart.</summary>
    public const string OrderingEventsQueue = "inventory.ordering-events";

    public static WolverineOptions ConsumeOrderingEvents(this WolverineOptions opts, MessagingSettings settings)
    {
        // TODO Lab 29:
        //   1. make Inventory's IIntegrationEventHandler<T> classes Wolverine handlers:
        //      opts.IncludeIntegrationEventHandlersFrom(typeof(ReserveStockWhenOrderPlaced).Assembly)
        //   2. with RabbitMQ, listen to OrderingEventsQueue bound to OrderingTopology.EventsExchange:
        //      opts.ListenToRabbitQueue(OrderingEventsQueue, q => q.BindExchange(...)).ListenerCount(1)
        _ = (settings, typeof(ReserveStockWhenOrderPlaced), OrderingTopology.EventsExchange, typeof(RabbitMqTransportExtensions));
        return opts;
    }
}
