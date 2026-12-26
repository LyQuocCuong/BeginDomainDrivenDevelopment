using System.Collections.Concurrent;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>Adapter for the IOrderRepository port. Replaced by EF Core + PostgreSQL in Lab 16 — nothing else changes.</summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<OrderId, Order> _orders = new();

    public Task<Order?> GetAsync(OrderId id, CancellationToken ct = default) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public Task<IReadOnlyList<Order>> GetManyAsync(IReadOnlyCollection<OrderId> ids, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Order>>([.. ids.Select(id => _orders.GetValueOrDefault(id)).OfType<Order>()]);

    public Task<IReadOnlyList<MarketplaceReference>> AlreadyImportedAsync(IReadOnlyCollection<MarketplaceReference> references,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MarketplaceReference>>(
            [.. _orders.Values.Select(o => o.MarketplaceReference).OfType<MarketplaceReference>().Where(references.Contains)]);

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
