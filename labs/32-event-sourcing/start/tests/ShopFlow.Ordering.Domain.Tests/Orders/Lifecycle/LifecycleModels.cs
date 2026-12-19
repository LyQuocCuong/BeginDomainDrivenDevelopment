using ShopFlow.Ordering.Domain.Orders;
using Stateless;
using Stateless.Graph;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Lifecycle;

/// <summary>
/// Lab 21 — the SAME lifecycle written four ways, so they can be compared side by side and checked by the same test.
/// Only <see cref="TableLifecycle"/> is used by the real <see cref="Order"/>; the other three live in the tests on
/// purpose (README ⚖️ explains the choice). Each answers one question: "fire this trigger in this status → where to?"
/// </summary>
public interface ILifecycleModel
{
    OrderStatus? Fire(OrderStatus from, OrderTrigger trigger);
}

// ---------------------------------------------------------------------------------------------------------------
// (1) enum + switch — what every method of Order did until Lab 20, gathered in one place.
// ---------------------------------------------------------------------------------------------------------------
public sealed class SwitchLifecycle : ILifecycleModel
{
    public OrderStatus? Fire(OrderStatus from, OrderTrigger trigger) => trigger switch
    {
        OrderTrigger.Place => from == OrderStatus.Draft ? OrderStatus.AwaitingPayment : null,
        OrderTrigger.ConfirmPayment => from == OrderStatus.AwaitingPayment ? OrderStatus.Paid : null,
        OrderTrigger.Pack => from == OrderStatus.Paid ? OrderStatus.Packed : null,
        OrderTrigger.Ship => from == OrderStatus.Packed ? OrderStatus.Shipped : null,
        OrderTrigger.Deliver => from == OrderStatus.Shipped ? OrderStatus.Delivered : null,
        OrderTrigger.RequestReturn => from == OrderStatus.Delivered ? OrderStatus.ReturnRequested : null,
        OrderTrigger.ReceiveReturn => from == OrderStatus.ReturnRequested ? OrderStatus.Returned : null,
        OrderTrigger.RejectReturn => from == OrderStatus.ReturnRequested ? OrderStatus.Delivered : null,
        OrderTrigger.RefundPartially =>
            from is OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped or OrderStatus.Returned ? from : null,
        OrderTrigger.RefundInFull =>
            from is OrderStatus.Paid or OrderStatus.Packed or OrderStatus.Shipped or OrderStatus.Returned ? OrderStatus.Refunded : null,
        OrderTrigger.Cancel => from is OrderStatus.Draft or OrderStatus.AwaitingPayment ? OrderStatus.Cancelled : null,
        _ => null,
    };
}

// ---------------------------------------------------------------------------------------------------------------
// (2) State pattern (GoF) — one class per status; a status overrides only the triggers it accepts.
//     Persistence: store the enum, rebuild the object with OrderState.For(status).
// ---------------------------------------------------------------------------------------------------------------
public abstract class OrderState
{
    public abstract OrderStatus Status { get; }

    // Default: refused. A status says yes by overriding.
    public virtual OrderState? Place() => null;
    public virtual OrderState? ConfirmPayment() => null;
    public virtual OrderState? Pack() => null;
    public virtual OrderState? Ship() => null;
    public virtual OrderState? Deliver() => null;
    public virtual OrderState? RequestReturn() => null;
    public virtual OrderState? ReceiveReturn() => null;
    public virtual OrderState? RejectReturn() => null;
    public virtual OrderState? RefundPartially() => null;
    public virtual OrderState? RefundInFull() => null;
    public virtual OrderState? Cancel() => null;

    public static OrderState For(OrderStatus status) => status switch
    {
        OrderStatus.Draft => new DraftState(),
        OrderStatus.AwaitingPayment => new AwaitingPaymentState(),
        OrderStatus.Paid => new PaidState(),
        OrderStatus.Packed => new PackedState(),
        OrderStatus.Shipped => new ShippedState(),
        OrderStatus.Delivered => new DeliveredState(),
        OrderStatus.ReturnRequested => new ReturnRequestedState(),
        OrderStatus.Returned => new ReturnedState(),
        OrderStatus.Refunded => new RefundedState(),
        OrderStatus.Cancelled => new CancelledState(),
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}

public sealed class DraftState : OrderState
{
    public override OrderStatus Status => OrderStatus.Draft;
    public override OrderState Place() => new AwaitingPaymentState();
    public override OrderState Cancel() => new CancelledState();
}

public sealed class AwaitingPaymentState : OrderState
{
    public override OrderStatus Status => OrderStatus.AwaitingPayment;
    public override OrderState ConfirmPayment() => new PaidState();
    public override OrderState Cancel() => new CancelledState();
}

/// <summary>Paid, Packed, Shipped and Returned share "money can be given back" — a base class instead of 4 copies.</summary>
public abstract class RefundableState : OrderState
{
    public override OrderState RefundPartially() => this;
    public override OrderState RefundInFull() => new RefundedState();
}

public sealed class PaidState : RefundableState
{
    public override OrderStatus Status => OrderStatus.Paid;
    public override OrderState Pack() => new PackedState();
}

public sealed class PackedState : RefundableState
{
    public override OrderStatus Status => OrderStatus.Packed;
    public override OrderState Ship() => new ShippedState();
}

public sealed class ShippedState : RefundableState
{
    public override OrderStatus Status => OrderStatus.Shipped;
    public override OrderState Deliver() => new DeliveredState();
}

public sealed class DeliveredState : OrderState
{
    public override OrderStatus Status => OrderStatus.Delivered;
    public override OrderState RequestReturn() => new ReturnRequestedState();
}

public sealed class ReturnRequestedState : OrderState
{
    public override OrderStatus Status => OrderStatus.ReturnRequested;
    public override OrderState ReceiveReturn() => new ReturnedState();
    public override OrderState RejectReturn() => new DeliveredState();
}

public sealed class ReturnedState : RefundableState
{
    public override OrderStatus Status => OrderStatus.Returned;
}

public sealed class RefundedState : OrderState
{
    public override OrderStatus Status => OrderStatus.Refunded;
}

public sealed class CancelledState : OrderState
{
    public override OrderStatus Status => OrderStatus.Cancelled;
}

public sealed class StatePatternLifecycle : ILifecycleModel
{
    public OrderStatus? Fire(OrderStatus from, OrderTrigger trigger)
    {
        var state = OrderState.For(from);
        var next = trigger switch
        {
            OrderTrigger.Place => state.Place(),
            OrderTrigger.ConfirmPayment => state.ConfirmPayment(),
            OrderTrigger.Pack => state.Pack(),
            OrderTrigger.Ship => state.Ship(),
            OrderTrigger.Deliver => state.Deliver(),
            OrderTrigger.RequestReturn => state.RequestReturn(),
            OrderTrigger.ReceiveReturn => state.ReceiveReturn(),
            OrderTrigger.RejectReturn => state.RejectReturn(),
            OrderTrigger.RefundPartially => state.RefundPartially(),
            OrderTrigger.RefundInFull => state.RefundInFull(),
            OrderTrigger.Cancel => state.Cancel(),
            _ => null,
        };
        return next?.Status;
    }
}

// ---------------------------------------------------------------------------------------------------------------
// (3) State machine library — Stateless (Apache-2.0). Declarative, with guards (PermitIf), entry/exit actions and
//     diagram export. The state is kept OUTSIDE the machine (accessor/mutator), so an aggregate can own it.
// ---------------------------------------------------------------------------------------------------------------
public sealed class StatelessLifecycle(Func<bool>? returnWindowOpen = null) : ILifecycleModel
{
    private readonly Func<bool> _returnWindowOpen = returnWindowOpen ?? (() => true);

    public StateMachine<OrderStatus, OrderTrigger> MachineFor(Func<OrderStatus> read, Action<OrderStatus> write)
    {
        var machine = new StateMachine<OrderStatus, OrderTrigger>(read, write);

        machine.Configure(OrderStatus.Draft)
            .Permit(OrderTrigger.Place, OrderStatus.AwaitingPayment)
            .Permit(OrderTrigger.Cancel, OrderStatus.Cancelled);
        machine.Configure(OrderStatus.AwaitingPayment)
            .Permit(OrderTrigger.ConfirmPayment, OrderStatus.Paid)
            .Permit(OrderTrigger.Cancel, OrderStatus.Cancelled);

        // Paid, Packed, Shipped and Returned share the refund rules — written once in Refundable(…).
        // (Stateless also has SubstateOf for real hierarchical states; it needs a super-state VALUE of the enum.)
        Refundable(machine.Configure(OrderStatus.Paid)).Permit(OrderTrigger.Pack, OrderStatus.Packed);
        Refundable(machine.Configure(OrderStatus.Packed)).Permit(OrderTrigger.Ship, OrderStatus.Shipped);
        Refundable(machine.Configure(OrderStatus.Shipped)).Permit(OrderTrigger.Deliver, OrderStatus.Delivered);
        Refundable(machine.Configure(OrderStatus.Returned));

        machine.Configure(OrderStatus.Delivered)
            .PermitIf(OrderTrigger.RequestReturn, OrderStatus.ReturnRequested, _returnWindowOpen, "within 7 days");
        machine.Configure(OrderStatus.ReturnRequested)
            .Permit(OrderTrigger.ReceiveReturn, OrderStatus.Returned)
            .Permit(OrderTrigger.RejectReturn, OrderStatus.Delivered);

        return machine;
    }

    private static StateMachine<OrderStatus, OrderTrigger>.StateConfiguration Refundable(
        StateMachine<OrderStatus, OrderTrigger>.StateConfiguration state) =>
        state.PermitReentry(OrderTrigger.RefundPartially).Permit(OrderTrigger.RefundInFull, OrderStatus.Refunded);

    public OrderStatus? Fire(OrderStatus from, OrderTrigger trigger)
    {
        var status = from;
        var machine = MachineFor(() => status, s => status = s);
        if (!machine.CanFire(trigger)) return null;

        machine.Fire(trigger);
        return status;
    }

    /// <summary>Stateless draws the diagram itself (Graphviz DOT; there is also MermaidGraph).</summary>
    public string ToDotGraph()
    {
        var status = OrderStatus.Draft;
        return UmlDotGraph.Format(MachineFor(() => status, s => status = s).GetInfo());
    }
}

// ---------------------------------------------------------------------------------------------------------------
// (4) Transition table — what production uses (src/ShopFlow.Ordering.Domain/Ordering/OrderLifecycle.cs).
// ---------------------------------------------------------------------------------------------------------------
public sealed class TableLifecycle : ILifecycleModel
{
    public OrderStatus? Fire(OrderStatus from, OrderTrigger trigger) => OrderLifecycle.Next(from, trigger);
}
