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

    /// <summary>Lab 37: several orders in ONE query — for jobs that treat many. Unknown ids are simply missing.</summary>
    Task<IReadOnlyList<Order>> GetManyAsync(IReadOnlyCollection<OrderId> ids, CancellationToken ct = default);

    /// <summary>Lab 37: which of these marketplace orders ShopFlow already has.</summary>
    Task<IReadOnlyList<MarketplaceReference>> AlreadyImportedAsync(IReadOnlyCollection<MarketplaceReference> references,
        CancellationToken ct = default);

    Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
}
