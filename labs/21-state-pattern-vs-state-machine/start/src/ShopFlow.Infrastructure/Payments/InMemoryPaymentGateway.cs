using System.Collections.Concurrent;
using ShopFlow.Application.Payments;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Infrastructure.Payments;

/// <summary>Fake payment provider: remembers every refund it was asked to make (the "bank statement").</summary>
public sealed class InMemoryPaymentGateway : IPaymentGateway
{
    public sealed record Refund(OrderId OrderId, Money Amount, string Reason);

    private readonly ConcurrentQueue<Refund> _refunds = new();

    public IReadOnlyCollection<Refund> Refunds => _refunds.ToArray();

    public Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default)
    {
        _refunds.Enqueue(new Refund(orderId, amount, reason));
        return Task.CompletedTask;
    }
}
