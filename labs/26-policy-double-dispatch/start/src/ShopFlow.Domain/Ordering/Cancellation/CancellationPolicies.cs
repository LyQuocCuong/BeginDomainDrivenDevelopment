using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;

namespace ShopFlow.Domain.Ordering.Cancellation;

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
#pragma warning disable CS9113 // `now` is for the TODO
public sealed class OverduePaymentCancellation(DateTimeOffset now) : ICancellationPolicy
{
    public static readonly TimeSpan PaymentWindow = TimeSpan.FromHours(24);

    public CancelledBy CancelledBy => CancelledBy.System;

    public string Reason => "Payment not received within 24 hours";

    // TODO Lab 26: allow only when at least PaymentWindow has passed since order.PlacedAt (compare with `now`).
    //  No PlacedAt (an order placed before Lab 26) → never overdue. Refuse with OrderErrors.NotOverdue(order.PlacedAt + PaymentWindow).
    public Result Allows(Order order) => Result.Success();
}
