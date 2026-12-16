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
        opts.IncludeIntegrationEventHandlersFrom(typeof(ReserveStockWhenOrderPlaced).Assembly);

        if (settings.UsesRabbitMq)
        {
            opts.ListenToRabbitQueue(OrderingEventsQueue, queue => queue.BindExchange(OrderingTopology.EventsExchange))
                // One message at a time: two reservations of the same SKU in parallel would only fight over its version.
                .ListenerCount(1)
                .PreFetchCount(10);
        }
        return opts;
    }
}
