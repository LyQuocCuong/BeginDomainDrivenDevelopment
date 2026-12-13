using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>
/// Unit of Work for the in-memory adapters (fast unit tests): objects are "stored" as soon as they are added, so
/// there is nothing to write and NO transaction, no rollback — the reason Lab 16 also tests against PostgreSQL.
/// It still dispatches the events recorded by every stored aggregate, exactly like EfUnitOfWork.
/// </summary>
public sealed class InMemoryUnitOfWork(
    InMemoryOrderRepository orders,
    InMemoryCustomerRepository customers,
    InMemoryCartRepository carts,
    IDomainEventDispatcher events) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        var raised = orders.All.Concat<IHasDomainEvents>(customers.All).Concat(carts.All)
            .SelectMany(aggregate => aggregate.PullDomainEvents())
            .ToList();

        return events.DispatchAsync(raised, ct);
    }
}
