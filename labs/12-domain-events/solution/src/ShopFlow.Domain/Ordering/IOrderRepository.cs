using ShopFlow.Domain.Customers;

namespace ShopFlow.Domain.Ordering;

/// <summary>
/// Port: the Domain says WHAT it needs ("give me an order, keep this order"); Infrastructure decides HOW
/// (in memory today, EF Core + PostgreSQL in Lab 16). The dependency points inwards.
/// </summary>
public interface IOrderRepository
{
    Task<Order?> GetAsync(OrderId id, CancellationToken ct = default);
    Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
