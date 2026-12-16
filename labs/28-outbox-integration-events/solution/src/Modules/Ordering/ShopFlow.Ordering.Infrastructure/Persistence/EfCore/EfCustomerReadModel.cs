using Microsoft.EntityFrameworkCore;
using ShopFlow.Ordering.Application.Promotions;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

public sealed class EfCustomerReadModel(OrderingDbContext db) : ICustomerReadModel
{
    // Lab 23: ToExpression(), NOT IsSatisfiedBy. An Expression goes to Queryable.CountAsync → EF Core writes
    // SELECT count(*) FROM "Customers" WHERE … — one number comes back. A Func (IsSatisfiedBy) would silently pick
    // Enumerable.Count instead and download EVERY customer to count them in memory (README, Break & Fix).
    public Task<int> CountAsync(Specification<Customer> specification, CancellationToken ct = default) =>
        db.Customers.AsNoTracking().CountAsync(specification.ToExpression(), ct);
}
