using ShopFlow.Application.Payments;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Infrastructure.Payments;

/// <summary>How long to wait before each retry. Two retries = three attempts at most.</summary>
public sealed record PaymentRetryOptions(IReadOnlyList<TimeSpan> Backoff)
{
    public static PaymentRetryOptions Default { get; } = new([TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(1)]);

    /// <summary>For tests: the same number of retries, no waiting.</summary>
    public static PaymentRetryOptions Immediate(int retries) => new(Enumerable.Repeat(TimeSpan.Zero, retries).ToArray());
}

/// <summary>
/// Lab 25 — DECORATOR: implements the same port it wraps, adds "try again" around it, and neither the refund handler nor
/// the real adapter knows it is there.
/// It retries ONLY <see cref="PaymentGatewayUnavailableException"/> (nothing was paid). A timeout is not retried: the
/// provider may have paid already, and a second call would refund the customer twice. Retrying those safely needs an
/// idempotency key the provider understands — a contract change, not something a decorator can add on its own.
/// </summary>
#pragma warning disable CS9113 // options and time are for the TODO
public sealed class RetryingPaymentGateway(IPaymentGateway inner, PaymentRetryOptions options, TimeProvider time)
    : IPaymentGateway
{
    // TODO Lab 25: call `inner`; on PaymentGatewayUnavailableException wait options.Backoff[retry] (Task.Delay with `time`)
    //  and try again, at most options.Backoff.Count retries. Let every OTHER exception through untouched — think about
    //  why a TimeoutException must not be retried. Tests: PaymentGatewayDecoratorTests.
    public Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default) =>
        inner.RefundAsync(orderId, amount, reason, ct);
}
