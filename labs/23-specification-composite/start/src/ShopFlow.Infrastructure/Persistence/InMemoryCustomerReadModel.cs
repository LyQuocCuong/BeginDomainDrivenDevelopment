using ShopFlow.Application.Promotions;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Customers;

namespace ShopFlow.Infrastructure.Persistence;

/// <summary>The same specification, evaluated in memory: compiled once, then IsSatisfiedBy per customer.</summary>
public sealed class InMemoryCustomerReadModel(InMemoryCustomerRepository store) : ICustomerReadModel
{
    public Task<int> CountAsync(Specification<Customer> specification, CancellationToken ct = default) =>
        Task.FromResult(store.All.Count(specification.IsSatisfiedBy));
}
