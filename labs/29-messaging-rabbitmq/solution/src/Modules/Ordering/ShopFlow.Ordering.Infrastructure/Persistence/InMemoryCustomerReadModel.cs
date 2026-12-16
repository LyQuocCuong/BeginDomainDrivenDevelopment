using ShopFlow.Ordering.Application.Promotions;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>The same specification, evaluated in memory: compiled once, then IsSatisfiedBy per customer.</summary>
public sealed class InMemoryCustomerReadModel(InMemoryCustomerRepository store) : ICustomerReadModel
{
    public Task<int> CountAsync(Specification<Customer> specification, CancellationToken ct = default) =>
        Task.FromResult(store.All.Count(specification.IsSatisfiedBy));
}
