using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Domain.Orders.Cancellation;

/// <summary>Who cancelled — kept on <see cref="OrderCancelled"/> (the e-mail, the report and support all differ).</summary>
public enum CancelledBy { Customer, Support, System }

/// <summary>
/// Lab 26 — POLICY: the rule "may THIS requester cancel THIS order?" as an object of the domain. One class per kind of
/// requester; the order does not know them, it only knows this interface.
/// DOUBLE DISPATCH: the caller picks the policy (first dispatch: <c>order.Cancel(policy)</c>), the order hands ITSELF
/// back to it (second dispatch: <c>policy.Allows(this)</c>). What happens depends on two runtime objects — who asks,
/// and the order as it is now — and no <c>if (user.IsAdmin)</c> exists anywhere.
/// </summary>
public interface ICancellationPolicy
{
    CancelledBy CancelledBy { get; }

    /// <summary>What the cancellation e-mail and the order history say.</summary>
    string Reason { get; }

    /// <summary>Only asked by <see cref="Order.Cancel"/>, after the lifecycle allowed a cancellation at all.</summary>
    Result Allows(Order order);
}

/// <summary>The customer, from the shop or the app: only her own order.</summary>
public sealed class CustomerCancellation(CustomerId requester, string? reason = null) : ICancellationPolicy
{
    public CancelledBy CancelledBy => CancelledBy.Customer;

    public string Reason { get; } = string.IsNullOrWhiteSpace(reason) ? "Cancelled by the customer" : reason.Trim();

    // Someone else's order answers exactly like an order that does not exist: no hint that the id is real.
    public Result Allows(Order order) => order.CustomerId == requester ? Result.Success() : OrderErrors.NotFound;
}

/// <summary>A support agent: any customer's order, but always with a reason (the customer will read it).</summary>
public sealed class SupportCancellation(string agentId, string? reason) : ICancellationPolicy
{
    public string AgentId { get; } = agentId;

    public CancelledBy CancelledBy => CancelledBy.Support;

    public string Reason { get; } = reason?.Trim() ?? "";

    public Result Allows(Order order) =>
        string.IsNullOrWhiteSpace(Reason) ? OrderErrors.ReasonRequired : Result.Success();
}

/// <summary>
/// The system (the overdue-orders job, Lab 09's corrective policy): only an order still unpaid
/// <see cref="PaymentWindow"/> after it was placed. The time is passed IN — the domain never reads a clock.
/// An order with no <see cref="Order.PlacedAt"/> (placed before Lab 26 recorded it) is never cancelled automatically.
/// </summary>
public sealed class OverduePaymentCancellation(DateTimeOffset now) : ICancellationPolicy
{
    public static readonly TimeSpan PaymentWindow = TimeSpan.FromHours(24);

    public CancelledBy CancelledBy => CancelledBy.System;

    public string Reason => "Payment not received within 24 hours";

    public Result Allows(Order order) =>
        order.PlacedAt is { } placed && now - placed >= PaymentWindow
            ? Result.Success()
            : OrderErrors.NotOverdue(order.PlacedAt + PaymentWindow);
}

/// <summary>
/// Lab 31 — the system again: the order's fulfilment process could not hold its stock (sold out between the availability
/// check at checkout and the reservation). Only an unpaid order can get here — the lifecycle refuses the others.
/// </summary>
public sealed class OutOfStockCancellation(string detail) : ICancellationPolicy
{
    public CancelledBy CancelledBy => CancelledBy.System;

    public string Reason { get; } = $"Out of stock: {detail}";

    public Result Allows(Order order) => Result.Success();
}
