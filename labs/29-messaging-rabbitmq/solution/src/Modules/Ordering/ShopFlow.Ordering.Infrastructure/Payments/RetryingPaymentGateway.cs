using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Payments;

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
public sealed class RetryingPaymentGateway(IPaymentGateway inner, PaymentRetryOptions options, TimeProvider time)
    : IPaymentGateway
{
    public async Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default)
    {
        for (var retry = 0; ; retry++)
        {
            try
            {
                await inner.RefundAsync(orderId, amount, reason, ct);
                return;
            }
            catch (PaymentGatewayUnavailableException) when (retry < options.Backoff.Count)
            {
                await Task.Delay(options.Backoff[retry], time, ct);
            }
        }
    }
}
