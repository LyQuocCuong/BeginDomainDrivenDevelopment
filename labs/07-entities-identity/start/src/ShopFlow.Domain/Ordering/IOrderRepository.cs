namespace ShopFlow.Domain.Ordering;

/// <summary>
/// Port: the Domain says WHAT it needs ("give me an order, keep this order"); Infrastructure decides HOW
/// (in memory today, EF Core + PostgreSQL in Lab 16). The dependency points inwards.
/// </summary>
public interface IOrderRepository
{
    // TODO Lab 07: take an OrderId — today nothing stops a caller from passing a customer's Guid here.
    Task<Order?> GetAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
