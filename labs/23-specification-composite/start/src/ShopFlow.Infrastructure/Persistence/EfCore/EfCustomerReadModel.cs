using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Promotions;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;

namespace ShopFlow.Infrastructure.Persistence.EfCore;

#pragma warning disable CS9113 // "db" is unread until the TODO below is done
public sealed class EfCustomerReadModel(ShopFlowDbContext db) : ICustomerReadModel
#pragma warning restore CS9113
{
    // Lab 23: ToExpression(), NOT IsSatisfiedBy. An Expression goes to Queryable.CountAsync → EF Core writes
    // SELECT count(*) FROM "Customers" WHERE … — one number comes back. A Func (IsSatisfiedBy) would silently pick
    // Enumerable.Count instead and download EVERY customer to count them in memory (README, Break & Fix).
    // TODO Lab 23: count in PostgreSQL — Queryable.CountAsync with the specification's EXPRESSION.
    // (CustomerReadModelTests checks the SQL: one "SELECT count(*) … WHERE …".)
    public Task<int> CountAsync(Specification<Customer> specification, CancellationToken ct = default) =>
        throw new NotImplementedException("TODO Lab 23: EfCustomerReadModel.CountAsync");
}
