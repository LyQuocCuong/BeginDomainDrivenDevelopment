using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Loyalty.Application;
using ShopFlow.Loyalty.Contracts;
using ShopFlow.Ordering.Contracts;
using Wolverine;
using Wolverine.RabbitMQ;

namespace ShopFlow.Loyalty.Infrastructure;

/// <summary>
/// Lab 36 — Loyalty LISTENS to Ordering's exchange through a queue of its own and PUBLISHES tier changes to its own
/// exchange. Ordering's fulfilment saga also handles OrderPaidIntegrationEvent: two handlers of one message type in one
/// process. Wolverine 6 would combine them into ONE handler (one transaction, one failure for both); a STICKY handler
/// keeps Loyalty's apart — it runs only for messages that reach Loyalty's queue, the saga only for its own.
/// </summary>
public static class LoyaltyMessaging
{
    public const string OrderEventsQueue = "loyalty.order-events";

    public static WolverineOptions RunLoyalty(this WolverineOptions opts, MessagingSettings settings)
    {
        opts.IncludeIntegrationEventHandlersFrom(typeof(EarnPointsWhenOrderPaid).Assembly);

        if (settings.UsesRabbitMq)
        {
            // Only the two events Loyalty handles (a topic binding per key): OrderPlaced never reaches this queue, so the
            // saga's handlers never run here.
            opts.ListenToRabbitQueue(OrderEventsQueue, queue =>
                {
                    queue.BindTopic(OrderingTopology.Topics.OrderPaid).ToExchange(OrderingTopology.EventsExchange);
                    queue.BindTopic(OrderingTopology.Topics.OrderRefunded).ToExchange(OrderingTopology.EventsExchange);
                })
                .ListenerCount(1)   // one member's paid + refunded events in order
                .AddStickyHandler(typeof(EarnPointsWhenOrderPaid))
                .AddStickyHandler(typeof(ReversePointsWhenOrderRefunded));
            opts.PublishMessage<MembershipTierChangedIntegrationEvent>().ToRabbitExchange(LoyaltyTopology.EventsExchange);
        }
        else
        {
            opts.LocalQueue(OrderEventsQueue).Sequential()
                .AddStickyHandler(typeof(EarnPointsWhenOrderPaid))
                .AddStickyHandler(typeof(ReversePointsWhenOrderRefunded));
            // A COPY of each Ordering event for Loyalty's queue (the fulfilment queue gets its own — OrderingMessaging).
            opts.PublishMessage<OrderPaidIntegrationEvent>().ToLocalQueue(OrderEventsQueue);
            opts.PublishMessage<OrderRefundedIntegrationEvent>().ToLocalQueue(OrderEventsQueue);
        }
        return opts;
    }
}
