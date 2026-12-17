using System.Text.Json.Serialization;

namespace ShopFlow.Ordering.Application.Fulfilment;

/// <summary>
/// Lab 31: where an order's fulfilment process is — the state of the SAGA, not of the order.
/// Stored by name in the saga's JSON row (readable in SQL, and a renumbering cannot change a running process).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<FulfilmentStep>))]
public enum FulfilmentStep
{
    ReservingStock,    // asked Inventory to hold the units
    AwaitingPayment,   // units held until the payment deadline (+ grace)
    ConfirmingStock,   // paid: asked Inventory to keep the units until shipping
    ReadyToShip,       // done: the warehouse can pack
    Cancelled,         // compensated: order cancelled, units released
    Refunded,          // compensated: paid but the units were lost — money given back
}

/// <summary>What happened to the process — a reply from Inventory, an event of the order, or a timeout.</summary>
public enum FulfilmentTrigger
{
    StockReserved,
    StockUnavailable,
    PaymentReceived,
    PaymentOverdue,
    OrderCancelled,
    StockConfirmed,
    StockLost,
}

/// <summary>
/// Lab 31 — the saga's state machine as DATA, exactly like <c>OrderLifecycle</c> (Lab 21): one row per allowed move.
/// Messages arrive late, twice, or out of order; a trigger with no row in the current step is IGNORED — that is how the
/// process stays correct without locks. Pure: tested row by row, no Wolverine.
/// What each move DOES (send a command, cancel the order, refund) lives in the saga (Infrastructure).
/// </summary>
public static class FulfilmentLifecycle
{
    public sealed record Transition(FulfilmentStep From, FulfilmentTrigger Trigger, FulfilmentStep To);

    public static IReadOnlyList<Transition> Transitions { get; } =
    [
        new(FulfilmentStep.ReservingStock, FulfilmentTrigger.StockReserved, FulfilmentStep.AwaitingPayment),
        new(FulfilmentStep.ReservingStock, FulfilmentTrigger.StockUnavailable, FulfilmentStep.Cancelled),
        new(FulfilmentStep.ReservingStock, FulfilmentTrigger.PaymentReceived, FulfilmentStep.ConfirmingStock),   // paid before the reply came
        new(FulfilmentStep.ReservingStock, FulfilmentTrigger.OrderCancelled, FulfilmentStep.Cancelled),

        new(FulfilmentStep.AwaitingPayment, FulfilmentTrigger.PaymentReceived, FulfilmentStep.ConfirmingStock),
        new(FulfilmentStep.AwaitingPayment, FulfilmentTrigger.PaymentOverdue, FulfilmentStep.Cancelled),
        new(FulfilmentStep.AwaitingPayment, FulfilmentTrigger.OrderCancelled, FulfilmentStep.Cancelled),

        new(FulfilmentStep.ConfirmingStock, FulfilmentTrigger.StockConfirmed, FulfilmentStep.ReadyToShip),
        new(FulfilmentStep.ConfirmingStock, FulfilmentTrigger.StockLost, FulfilmentStep.Refunded),
    ];

    private static readonly Dictionary<(FulfilmentStep, FulfilmentTrigger), FulfilmentStep> Table =
        Transitions.ToDictionary(t => (t.From, t.Trigger), t => t.To);

    /// <summary>Where the trigger leads, or null when it means nothing now (late, duplicate, out of order).</summary>
    public static FulfilmentStep? Next(FulfilmentStep from, FulfilmentTrigger trigger) =>
        Table.TryGetValue((from, trigger), out var to) ? to : null;

    public static bool IsFinal(FulfilmentStep step) => Transitions.All(t => t.From != step);
}
