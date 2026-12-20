using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Domain.Tests.Orders.Lifecycle;

/// <summary>
/// Lab 21 — the lifecycle as the BA (Trang, Operations) signed it off, written independently of the production code.
/// Every implementation must match it EXACTLY: allowed transitions lead where it says, and EVERY other
/// (status, trigger) pair is refused. A forgotten switch branch or an extra row shows up here, by name.
/// </summary>
public static class ApprovedLifecycle
{
    private const string SignedOff = """
        Draft           --Place-->            AwaitingPayment
        Draft           --Cancel-->           Cancelled
        AwaitingPayment --ConfirmPayment-->   Paid
        AwaitingPayment --Cancel-->           Cancelled
        Paid            --Pack-->             Packed
        Paid            --RefundPartially-->  Paid
        Paid            --RefundInFull-->     Refunded
        Packed          --Ship-->             Shipped
        Packed          --RefundPartially-->  Packed
        Packed          --RefundInFull-->     Refunded
        Shipped         --Deliver-->          Delivered
        Shipped         --RefundPartially-->  Shipped
        Shipped         --RefundInFull-->     Refunded
        Delivered       --RequestReturn-->    ReturnRequested
        ReturnRequested --ReceiveReturn-->    Returned
        ReturnRequested --RejectReturn-->     Delivered
        Returned        --RefundPartially-->  Returned
        Returned        --RefundInFull-->     Refunded
        """;

    public static IReadOnlyDictionary<(OrderStatus From, OrderTrigger Trigger), OrderStatus> Transitions { get; } =
        SignedOff.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(
                parts => (Enum.Parse<OrderStatus>(parts[0]), Enum.Parse<OrderTrigger>(parts[1].Trim('-', '>'))),
                parts => Enum.Parse<OrderStatus>(parts[2]));

    public static OrderStatus? Expected(OrderStatus from, OrderTrigger trigger) =>
        Transitions.TryGetValue((from, trigger), out var to) ? to : null;

    /// <summary>Every (status, trigger) pair: 10 × 11 = 110 questions each implementation must answer correctly.</summary>
    public static IEnumerable<(OrderStatus From, OrderTrigger Trigger)> AllPairs() =>
        from status in Enum.GetValues<OrderStatus>()
        from trigger in Enum.GetValues<OrderTrigger>()
        select (status, trigger);
}
