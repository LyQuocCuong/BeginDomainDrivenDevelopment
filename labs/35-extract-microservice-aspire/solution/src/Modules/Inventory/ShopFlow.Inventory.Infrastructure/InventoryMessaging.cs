using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using Wolverine;
using Wolverine.RabbitMQ;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 31 — Inventory's messaging: it LISTENS to its own command queue and PUBLISHES its replies to its own exchange.
/// It no longer binds to Ordering's exchange (Lab 29): who asks is not its business — the asker binds a queue to
/// <see cref="InventoryTopology.RepliesExchange"/>. Without RabbitMQ, Wolverine routes commands and replies in process.
/// </summary>
public static class InventoryMessaging
{
    public static WolverineOptions ConsumeInventoryCommands(this WolverineOptions opts, MessagingSettings settings)
    {
        opts.IncludeIntegrationEventHandlersFrom(typeof(ReserveStockHandler).Assembly);

        if (settings.UsesRabbitMq)
        {
            opts.ListenToRabbitQueue(InventoryTopology.CommandsQueue)
                // One command at a time: two reservations of the same SKU in parallel would only fight over its version.
                .ListenerCount(1)
                .PreFetchCount(10);

            opts.PublishMessage<ReservationMade>().ToRabbitExchange(InventoryTopology.RepliesExchange);
            opts.PublishMessage<ReservationRefused>().ToRabbitExchange(InventoryTopology.RepliesExchange);
            opts.PublishMessage<ReservationConfirmed>().ToRabbitExchange(InventoryTopology.RepliesExchange);
            opts.PublishMessage<ReservationLost>().ToRabbitExchange(InventoryTopology.RepliesExchange);
        }
        else
        {
            opts.LocalQueue(InventoryTopology.CommandsQueue).Sequential();   // in process, same one-at-a-time rule
            opts.PublishMessage<ReserveStock>().ToLocalQueue(InventoryTopology.CommandsQueue);
            opts.PublishMessage<ConfirmReservation>().ToLocalQueue(InventoryTopology.CommandsQueue);
            opts.PublishMessage<ReleaseStock>().ToLocalQueue(InventoryTopology.CommandsQueue);
        }
        return opts;
    }
}
