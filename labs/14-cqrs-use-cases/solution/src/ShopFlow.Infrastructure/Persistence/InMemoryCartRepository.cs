using System.Collections.Concurrent;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Customers;

namespace ShopFlow.Infrastructure.Persistence;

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

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}
