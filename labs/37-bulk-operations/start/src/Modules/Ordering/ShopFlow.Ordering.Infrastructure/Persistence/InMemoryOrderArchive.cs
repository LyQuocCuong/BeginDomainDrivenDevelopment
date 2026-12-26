using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>Lab 37: the same port over the in-memory store — here the specification filters objects instead of rows.</summary>
public sealed class InMemoryOrderArchive(InMemoryOrderRepository store) : IOrderArchive
{
    public Task<int> ArchiveAsync(Specification<Order> which, DateTimeOffset at, CancellationToken ct = default) =>
        Task.FromResult(store.All.Where(which.IsSatisfiedBy).ToList().Count(order => order.Archive(at).IsSuccess));
}
