using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Domain.Carts;

public interface ICartRepository
{
    Task<Cart?> GetForCustomerAsync(CustomerId customerId, CancellationToken ct = default);
    Task AddAsync(Cart cart, CancellationToken ct = default);
}
