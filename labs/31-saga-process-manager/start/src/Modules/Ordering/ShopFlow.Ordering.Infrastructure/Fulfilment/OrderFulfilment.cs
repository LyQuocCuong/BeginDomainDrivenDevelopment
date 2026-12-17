using Microsoft.Extensions.Logging;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Ordering.Application.Fulfilment;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;
using Wolverine;
using Wolverine.Persistence.Sagas;

namespace ShopFlow.Ordering.Infrastructure.Fulfilment;

/// <summary>Lab 31: the payment deadline of one order — a message Wolverine delivers to the saga later (scheduled).</summary>
public sealed record PaymentDeadline(Guid Id) : TimeoutMessage(OverduePaymentCancellation.PaymentWindow);

/// <summary>
/// Lab 31 — the PROCESS MANAGER of an order's fulfilment, as a Wolverine SAGA (orchestration):
/// <code>
/// OrderPlaced → ReserveStock ─▶ ReservationMade → (wait for the payment, deadline 24 h)
///                             └▶ ReservationRefused → cancel the order                      [compensation]
/// OrderPaid   → ConfirmReservation ─▶ ReservationConfirmed → ready to ship
///                                  └▶ ReservationLost → refund the order                     [compensation]
/// PaymentDeadline / OrderCancelled → cancel the order (deadline) + ReleaseStock              [compensation]
/// </code>
/// One instance per order (Id = OrderId), stored by Wolverine between messages (in memory, or a PostgreSQL table
/// "wolverine.order_fulfilment" with an optimistic version). Every move goes through <see cref="FulfilmentLifecycle"/>:
/// a late, duplicate or out-of-order message has no row and is ignored. It talks to Inventory ONLY with messages and
/// to the order ONLY through Ordering's use cases — it holds no business rule of either.
/// </summary>
public sealed class OrderFulfilment : Saga
{
    /// <summary>Inventory holds the units a little LONGER than the payment window: the deadline normally wins.</summary>
    public static readonly TimeSpan HoldGrace = TimeSpan.FromHours(1);

    public Guid Id { get; set; }

    public FulfilmentStep Step { get; set; }

    public List<StockLine> Items { get; set; } = [];

    public DateTimeOffset HoldUntil { get; set; }

    // ---- start ----

    public static async Task<(OrderFulfilment, OutgoingMessages)> StartAsync(
        OrderPlacedIntegrationEvent placed, IDispatcher dispatcher, ILogger<OrderFulfilment> logger)
    {
        var saga = new OrderFulfilment
        {
            Id = placed.OrderId,
            Step = FulfilmentStep.ReservingStock,
            Items = placed.Items.Select(i => new StockLine(i.Sku, i.Quantity)).ToList(),
            HoldUntil = placed.OccurredAt + OverduePaymentCancellation.PaymentWindow + HoldGrace,
        };

        // OrderPlaced delivered AGAIN after the order was cancelled (and this saga deleted) must not hold stock again.
        if (await dispatcher.QueryAsync(new GetOrderByIdQuery(placed.OrderId)) is not { Status: nameof(OrderStatus.AwaitingPayment) })
        {
            logger.LogInformation("Order {OrderId} is no longer awaiting payment: no fulfilment", placed.OrderId);
            saga.MarkCompleted();
            return (saga, []);
        }

        // CommandId = the event's id: the same OrderPlaced always asks for the SAME reservation (Inventory's inbox).
        return (saga, [new ReserveStock(placed.EventId, placed.OrderId, saga.Items, saga.HoldUntil)]);
    }

    // ---- Inventory's replies ----

    public OutgoingMessages Handle([SagaIdentityFrom(nameof(ReservationMade.OrderId))] ReservationMade made,
        ILogger<OrderFulfilment> logger) =>
        Move(FulfilmentTrigger.StockReserved, logger) ? [new PaymentDeadline(Id)] : [];

    public async Task Handle([SagaIdentityFrom(nameof(ReservationRefused.OrderId))] ReservationRefused refused,
        IDispatcher dispatcher, ILogger<OrderFulfilment> logger)
    {
        if (!CanMove(FulfilmentTrigger.StockUnavailable, logger)) return;

        // TODO Lab 31 (2): COMPENSATE — Inventory could not hold the units, so the order must be undone.
        //   Send CancelOrderForFulfilmentCommand(Id, FulfilmentCancellation.OutOfStock, refused.Reason) through the
        //   dispatcher; on failure THROW (Wolverine retries); then Move(FulfilmentTrigger.StockUnavailable, logger).
        //   Nothing was held: there is nothing to release.
        await Task.CompletedTask;
    }

    public OutgoingMessages Handle([SagaIdentityFrom(nameof(ReservationConfirmed.OrderId))] ReservationConfirmed confirmed,
        ILogger<OrderFulfilment> logger)
    {
        Move(FulfilmentTrigger.StockConfirmed, logger);
        return [];
    }

    public async Task Handle([SagaIdentityFrom(nameof(ReservationLost.OrderId))] ReservationLost lost,
        IDispatcher dispatcher, ILogger<OrderFulfilment> logger)
    {
        if (!CanMove(FulfilmentTrigger.StockLost, logger)) return;

        // TODO Lab 31 (3): the payment cannot be "un-done" — its COMPENSATION is a refund.
        //   Read the order (GetOrderByIdQuery) for its AmountDue, send RefundOrderCommand(Id, amount,
        //   $"Out of stock after payment: {lost.Reason}"); a failure other than "order.not_refundable" (= refunded
        //   already, e.g. a redelivery) must THROW; then Move(FulfilmentTrigger.StockLost, logger).
        await Task.CompletedTask;
    }

    // ---- the order's own events ----

    public OutgoingMessages Handle([SagaIdentityFrom(nameof(OrderPaidIntegrationEvent.OrderId))] OrderPaidIntegrationEvent paid,
        ILogger<OrderFulfilment> logger) =>
        Move(FulfilmentTrigger.PaymentReceived, logger) ? [new ConfirmReservation(paid.EventId, Id, Items)] : [];

    public OutgoingMessages Handle([SagaIdentityFrom(nameof(OrderCancelledIntegrationEvent.OrderId))] OrderCancelledIntegrationEvent cancelled,
        ILogger<OrderFulfilment> logger) =>
        Move(FulfilmentTrigger.OrderCancelled, logger) ? [Release(cancelled.EventId, "Order cancelled")] : [];

    // ---- the timeout ----

    public async Task<OutgoingMessages> Handle(PaymentDeadline deadline, IDispatcher dispatcher, ILogger<OrderFulfilment> logger)
    {
        if (!CanMove(FulfilmentTrigger.PaymentOverdue, logger)) return [];

        // TODO Lab 31 (1): the ticket's bug lives here — the deadline passed, the order must be cancelled AND its units
        //   given back, or they stay "held" for an order nobody will ever pay.
        //   Undo in REVERSE order: first CancelOrderForFulfilmentCommand(Id, FulfilmentCancellation.PaymentOverdue) — the
        //   domain's policy may still refuse (too early, just paid): then log and change nothing. Otherwise
        //   Move(FulfilmentTrigger.PaymentOverdue, logger) and return the compensation:
        //   [Release(Guid.CreateVersion7(), "Payment not received in time")].
        await Task.CompletedTask;
        return [];
    }

    // ---- messages for a saga that has already ended ----

    /// <summary>The hold arrived after the process ended (cancelled meanwhile): give the units straight back.</summary>
    public static void NotFound(ReservationMade made)
    {
        // TODO Lab 31 (4): no saga any more (cancelled meanwhile) — but Inventory DID hold the units. Return a
        //   ReleaseStock(Guid.CreateVersion7(), made.OrderId, made.Items, "Held after the fulfilment ended") instead
        //   (change the return type): Wolverine sends what NotFound returns.
    }

    public static void NotFound(ReservationRefused refused) { }
    public static void NotFound(ReservationConfirmed confirmed) { }
    public static void NotFound(ReservationLost lost) { }
    public static void NotFound(OrderPaidIntegrationEvent paid) { }
    public static void NotFound(OrderCancelledIntegrationEvent cancelled) { }

    // ---- the state machine ----

    private ReleaseStock Release(Guid commandId, string reason) => new(commandId, Id, Items, reason);

    private bool CanMove(FulfilmentTrigger trigger, ILogger logger)
    {
        if (FulfilmentLifecycle.Next(Step, trigger) is not null) return true;
        logger.LogInformation("Fulfilment of order {OrderId}: {Trigger} ignored in step {Step}", Id, trigger, Step);
        return false;
    }

    private bool Move(FulfilmentTrigger trigger, ILogger logger)
    {
        if (!CanMove(trigger, logger)) return false;
        Step = FulfilmentLifecycle.Next(Step, trigger)!.Value;
        if (FulfilmentLifecycle.IsFinal(Step)) MarkCompleted();   // Wolverine deletes the saga's state
        return true;
    }
}
