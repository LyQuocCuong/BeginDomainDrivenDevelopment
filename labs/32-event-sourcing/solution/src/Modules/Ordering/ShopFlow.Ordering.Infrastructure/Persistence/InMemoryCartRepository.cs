using System.Collections.Concurrent;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

public sealed class InMemoryCartRepository : ICartRepository
{
    private readonly ConcurrentDictionary<CustomerId, Cart> _carts = new();

    public Task<Cart?> GetForCustomerAsync(CustomerId customerId, CancellationToken ct = default) =>
        Task.FromResult(_carts.GetValueOrDefault(customerId));

    public Task AddAsync(Cart cart, CancellationToken ct = default)
    {
        _carts[cart.CustomerId] = cart;
        return Task.CompletedTask;
    }

    /// <summary>Everything stored — read by <see cref="InMemoryUnitOfWork"/> to collect pending domain events.</summary>
    internal IEnumerable<Cart> All => _carts.Values;
}
