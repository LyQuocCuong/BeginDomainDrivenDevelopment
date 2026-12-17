using System.Collections.Concurrent;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Payments;

/// <summary>Fake payment provider: remembers every refund it was asked to make (the "bank statement").</summary>
public sealed class InMemoryPaymentGateway : IPaymentGateway
{
    public sealed record Refund(OrderId OrderId, Money Amount, string Reason);

    private readonly ConcurrentQueue<Refund> _refunds = new();
    private int _unavailableCalls;
    private int _timeoutsAfterPaying;
    private int _calls;

    public IReadOnlyCollection<Refund> Refunds => _refunds.ToArray();

    /// <summary>How many times the provider was called — every retry counts (Lab 25).</summary>
    public int Calls => _calls;

    /// <summary>Lab 25: the next <paramref name="calls"/> calls are refused before anything is paid (an outage).</summary>
    public void BeUnavailableFor(int calls) => Interlocked.Exchange(ref _unavailableCalls, calls);

    /// <summary>Lab 25: the next call PAYS the refund, then the answer is lost on the way back (a timeout).</summary>
    public void TimeOutAfterPayingNext() => Interlocked.Exchange(ref _timeoutsAfterPaying, 1);

    public Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _calls);
        if (Interlocked.Decrement(ref _unavailableCalls) >= 0)
            throw new PaymentGatewayUnavailableException("Payment provider answered 503 Service Unavailable.");
        Interlocked.Exchange(ref _unavailableCalls, 0);

        _refunds.Enqueue(new Refund(orderId, amount, reason));

        if (Interlocked.Exchange(ref _timeoutsAfterPaying, 0) == 1)
            throw new TimeoutException("No answer from the payment provider within 30 s.");
        return Task.CompletedTask;
    }
}
