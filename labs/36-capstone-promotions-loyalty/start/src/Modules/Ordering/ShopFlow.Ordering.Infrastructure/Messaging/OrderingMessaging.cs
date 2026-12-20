using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Loyalty.Contracts;
using ShopFlow.Ordering.Application.Customers;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Infrastructure.Fulfilment;
using Wolverine;
using Wolverine.Configuration;
using Wolverine.RabbitMQ;
using Wolverine.RDBMS;

namespace ShopFlow.Ordering.Infrastructure.Messaging;

/// <summary>
/// Lab 29 — what the Ordering module PUBLISHES, and where. Ordering knows its own exchange, never who listens.
/// Lab 31 — and the order's FULFILMENT process (<see cref="OrderFulfilment"/>): it listens to Ordering's own events and
/// to Inventory's replies, and sends Inventory's commands to Inventory's queue.
/// Without RabbitMQ the same messages travel through local queues (in process).
/// </summary>
public static class OrderingMessaging
{
    /// <summary>Lab 31: the saga's messages, one at a time — two replies for the same order must not race.</summary>
    public const string FulfilmentQueue = "ordering.fulfilment";

    /// <summary>Lab 31: Ordering's queue for Inventory's replies (bound to Inventory's exchange).</summary>
    public const string StockRepliesQueue = "ordering.stock-replies";

    public static WolverineOptions PublishOrderingEvents(this WolverineOptions opts, MessagingSettings settings)
    {
        if (settings.UsesRabbitMq)
        {
            // Lab 36: one routing key per event type on a topic exchange — subscribers pick the events they handle.
            opts.PublishMessage<OrderPlacedIntegrationEvent>().ToOrderingTopic(OrderingTopology.Topics.OrderPlaced);
            opts.PublishMessage<OrderPaidIntegrationEvent>().ToOrderingTopic(OrderingTopology.Topics.OrderPaid);
            opts.PublishMessage<OrderCancelledIntegrationEvent>().ToOrderingTopic(OrderingTopology.Topics.OrderCancelled);
            opts.PublishMessage<OrderRefundedIntegrationEvent>().ToOrderingTopic(OrderingTopology.Topics.OrderRefunded);
        }
        return opts;
    }

    private static void ToOrderingTopic(this IPublishToExpression publishing, string routingKey) =>
        publishing.ToRabbitRoutingKey(OrderingTopology.EventsExchange, routingKey, exchange => exchange.ExchangeType = ExchangeType.Topic);

    /// <summary>Lab 36: Ordering's queue for the Loyalty context's tier changes (bound to Loyalty's exchange).</summary>
    public const string LoyaltyEventsQueue = "ordering.loyalty-events";

    /// <summary>
    /// Lab 36 — Ordering keeps a COPY of each customer's tier (pricing needs it at checkout); Loyalty owns it and says when
    /// it changes. Ordering binds its own queue to Loyalty's exchange: Loyalty never knows who listens.
    /// </summary>
    public static WolverineOptions FollowMembershipTiers(this WolverineOptions opts, MessagingSettings settings)
    {
        opts.Discovery.IncludeType<MoveCustomerToTierWhenMembershipChanged>();
        if (settings.UsesRabbitMq)
            opts.ListenToRabbitQueue(LoyaltyEventsQueue, queue => queue.BindExchange(LoyaltyTopology.EventsExchange));
        else
            opts.PublishMessage<MembershipTierChangedIntegrationEvent>().ToLocalQueue(LoyaltyEventsQueue);
        return opts;
    }

    public static WolverineOptions RunOrderFulfilment(this WolverineOptions opts, MessagingSettings settings)
    {
        // Saga types are not found by convention here (DisableConventionalDiscovery): include it explicitly.
        opts.Discovery.IncludeType<OrderFulfilment>();

        // Durable: Wolverine keeps each saga as a JSON row in wolverine.order_fulfilment (created at start-up), with a
        // version checked on every save. In memory otherwise.
        if (settings.IsDurable)
            opts.AddSagaType<OrderFulfilment>("order_fulfilment");

        if (settings.UsesRabbitMq)
        {
            opts.PublishMessage<ReserveStock>().ToRabbitQueue(InventoryTopology.CommandsQueue);
            opts.PublishMessage<ConfirmReservation>().ToRabbitQueue(InventoryTopology.CommandsQueue);
            opts.PublishMessage<ReleaseStock>().ToRabbitQueue(InventoryTopology.CommandsQueue);

            // Lab 36: only the events the saga handles — not OrderRefunded, which is Loyalty's business.
            opts.ListenToRabbitQueue(FulfilmentQueue, queue =>
                {
                    queue.BindTopic(OrderingTopology.Topics.OrderPlaced).ToExchange(OrderingTopology.EventsExchange);
                    queue.BindTopic(OrderingTopology.Topics.OrderPaid).ToExchange(OrderingTopology.EventsExchange);
                    queue.BindTopic(OrderingTopology.Topics.OrderCancelled).ToExchange(OrderingTopology.EventsExchange);
                })
                .ListenerCount(1);
            opts.ListenToRabbitQueue(StockRepliesQueue, queue => queue.BindExchange(InventoryTopology.RepliesExchange))
                .ListenerCount(1);
        }
        else
        {
            // In process: the saga's messages share ONE sequential local queue (like ListenerCount(1) on RabbitMQ).
            opts.LocalQueue(FulfilmentQueue).Sequential();
            opts.PublishMessage<OrderPlacedIntegrationEvent>().ToLocalQueue(FulfilmentQueue);
            opts.PublishMessage<OrderPaidIntegrationEvent>().ToLocalQueue(FulfilmentQueue);
            opts.PublishMessage<OrderCancelledIntegrationEvent>().ToLocalQueue(FulfilmentQueue);
            opts.PublishMessage<ReservationMade>().ToLocalQueue(FulfilmentQueue);
            opts.PublishMessage<ReservationRefused>().ToLocalQueue(FulfilmentQueue);
            opts.PublishMessage<ReservationConfirmed>().ToLocalQueue(FulfilmentQueue);
            opts.PublishMessage<ReservationLost>().ToLocalQueue(FulfilmentQueue);
        }
        opts.PublishMessage<PaymentDeadline>().ToLocalQueue(FulfilmentQueue);   // a timeout never leaves the process
        return opts;
    }
}
