using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Domain.Orders;

/// <summary>
/// Port: the Domain says WHAT it needs ("give me an order, keep this order"); Infrastructure decides HOW
/// (in memory or EF Core + PostgreSQL). The dependency points inwards.
/// Lab 16: a repository loads and adds aggregates; it does NOT save. Committing is the Unit of Work's job
/// (IUnitOfWork), because one use case may touch several repositories and must commit them together.
/// </summary>
public interface IOrderRepository
{
    Task<Order?> GetAsync(OrderId id, CancellationToken ct = default);
    Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
}
