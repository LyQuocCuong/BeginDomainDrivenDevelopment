using System.Collections.Concurrent;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Infrastructure.Persistence;

/// <summary>Adapter for the IOrderRepository port. Replaced by EF Core + PostgreSQL in Lab 16 — nothing else changes.</summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<OrderId, Order> _orders = new();

    public Task<Order?> GetAsync(OrderId id, CancellationToken ct = default) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default) =>
        Task.FromResult(_orders.Values.Count(o => o.CustomerId == customerId && o.Status == OrderStatus.AwaitingPayment));

    public Task AddAsync(Order order, CancellationToken ct = default)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    /// <summary>Everything stored — read by <see cref="InMemoryUnitOfWork"/> to collect pending domain events.</summary>
    internal IEnumerable<Order> All => _orders.Values;
}
