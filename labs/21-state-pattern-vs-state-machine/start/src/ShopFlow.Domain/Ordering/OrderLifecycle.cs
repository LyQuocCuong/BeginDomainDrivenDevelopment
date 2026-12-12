using System.Text;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// Lab 21 — the order's state machine as DATA: one row per allowed transition, nothing else. It answers only
/// "may this trigger fire in this status, and where does it lead?". What HAPPENS on a transition (checking the amount,
/// pricing, raising events) stays in the methods of <see cref="Order"/>.
/// <para>
/// Why a table and not the State pattern or the Stateless library? ShopFlow's statuses do not BEHAVE differently —
/// they only allow different moves. A table is the smallest thing that says exactly that: readable by a BA,
/// testable row by row, exportable as a diagram, no dependency in the domain. (README ⚖️ compares the four options.)
/// </para>
/// </summary>
public static class OrderLifecycle
{
    public sealed record Transition(OrderStatus From, OrderTrigger Trigger, OrderStatus To);

    public static IReadOnlyList<Transition> Transitions { get; } =
    [
        new(OrderStatus.Draft, OrderTrigger.Place, OrderStatus.AwaitingPayment),
        new(OrderStatus.Draft, OrderTrigger.Cancel, OrderStatus.Cancelled),

        new(OrderStatus.AwaitingPayment, OrderTrigger.ConfirmPayment, OrderStatus.Paid),
        new(OrderStatus.AwaitingPayment, OrderTrigger.Cancel, OrderStatus.Cancelled),

        new(OrderStatus.Paid, OrderTrigger.Pack, OrderStatus.Packed),
        new(OrderStatus.Paid, OrderTrigger.RefundPartially, OrderStatus.Paid),
        new(OrderStatus.Paid, OrderTrigger.RefundInFull, OrderStatus.Refunded),

        new(OrderStatus.Packed, OrderTrigger.Ship, OrderStatus.Shipped),

        // TODO Lab 21 (SF-1701): the rest of the lifecycle signed off by Operations — see the BA table in
        //   tests/ShopFlow.Domain.Tests/Ordering/Lifecycle/ApprovedLifecycle.cs:
        //   • Packed: RefundPartially (stays Packed), RefundInFull → Refunded
        //   • Shipped: Deliver → Delivered, RefundPartially (stays), RefundInFull → Refunded
        //   • Delivered: RequestReturn → ReturnRequested
        //   • ReturnRequested: ReceiveReturn → Returned, RejectReturn → Delivered
        //   • Returned: RefundPartially (stays), RefundInFull → Refunded
    ];

    private static readonly Dictionary<(OrderStatus, OrderTrigger), OrderStatus> Table =
        Transitions.ToDictionary(t => (t.From, t.Trigger), t => t.To);

    public static bool CanFire(OrderStatus from, OrderTrigger trigger) => Table.ContainsKey((from, trigger));

    /// <summary>Where the trigger leads, or null if it is not allowed in this status.</summary>
    public static OrderStatus? Next(OrderStatus from, OrderTrigger trigger) =>
        Table.TryGetValue((from, trigger), out var to) ? to : null;

    /// <summary>What can be done now — e.g. which buttons a back-office screen should show.</summary>
    public static IReadOnlyList<OrderTrigger> PermittedTriggers(OrderStatus from) =>
        Transitions.Where(t => t.From == from).Select(t => t.Trigger).ToList();

    /// <summary>A status nothing can leave (the end of the order's life).</summary>
    public static bool IsFinal(OrderStatus status) => Transitions.All(t => t.From != status);

    /// <summary>
    /// The table as a Mermaid state diagram — living documentation for BAs and support: generated from the code,
    /// so it cannot drift (a test compares it with docs/order-lifecycle.md).
    /// </summary>
    public static string ToMermaid()
    {
        // TODO Lab 21: build a Mermaid state diagram from Transitions, exactly in this shape (the test compares it with
        //   docs/order-lifecycle.md):
        //     stateDiagram-v2
        //         [*] --> Draft
        //         {From} --> {To} : {Trigger}        ← one line per row, in table order
        //         {final status} --> [*]             ← one line per IsFinal status, in enum order
        //   Every line is indented with 4 spaces and ends with "\n".
        throw new NotImplementedException("TODO Lab 21: OrderLifecycle.ToMermaid()");
    }
}
