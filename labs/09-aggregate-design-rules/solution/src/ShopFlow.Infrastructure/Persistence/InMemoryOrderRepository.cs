using System.Collections.Concurrent;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Infrastructure.Persistence;

/// <summary>Adapter for the IOrderRepository port. Replaced by EF Core + PostgreSQL in Lab 16 — nothing else changes.</summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<OrderId, Order> _orders = new();

    public Task<Order?> GetAsync(OrderId id, CancellationToken ct = default) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public Task AddAsync(Order order, CancellationToken ct = default)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}
