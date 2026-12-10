using ShopFlow.Domain.Customers;

namespace ShopFlow.Domain.Carts;

public interface ICartRepository
{
    Task<Cart?> GetForCustomerAsync(CustomerId customerId, CancellationToken ct = default);
    Task AddAsync(Cart cart, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
