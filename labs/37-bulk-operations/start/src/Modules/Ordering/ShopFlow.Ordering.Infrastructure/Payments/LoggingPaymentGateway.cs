using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Payments;

/// <summary>
/// Lab 25 — DECORATOR: one log line per call to the provider, with its duration. Registered INSIDE the retry decorator,
/// so every attempt is logged and ops can see a flaky provider even when the refund finally went through.
/// </summary>
public sealed class LoggingPaymentGateway(IPaymentGateway inner, ILogger<LoggingPaymentGateway>? logger = null)
    : IPaymentGateway
{
    private readonly ILogger _logger = logger ?? NullLogger<LoggingPaymentGateway>.Instance;

    public async Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            await inner.RefundAsync(orderId, amount, reason, ct);
            _logger.LogInformation("Refund of {Amount} for order {OrderId} accepted by the payment provider in {ElapsedMs} ms",
                amount, orderId.Value, watch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Refund of {Amount} for order {OrderId} failed after {ElapsedMs} ms: {Failure}",
                amount, orderId.Value, watch.ElapsedMilliseconds, ex.GetType().Name);
            throw;   // a decorator adds behaviour; it never changes the outcome of the call it wraps
        }
    }
}
