using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Infrastructure.Outbox;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>
/// Unit of Work for the in-memory adapters (fast unit tests): objects are "stored" as soon as they are added, so
/// there is nothing to write and NO transaction, no rollback — the reason Lab 16 also tests against PostgreSQL.
/// Like EfUnitOfWork it writes the integration events to the (in-memory) outbox, then dispatches the domain events.
/// </summary>
public sealed class InMemoryUnitOfWork(
    InMemoryOrderRepository orders,
    InMemoryCustomerRepository customers,
    InMemoryCartRepository carts,
    IDomainEventDispatcher events,
    InMemoryOrderingOutbox outbox,
    OrderingIntegrationEvents integrationEvents) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        var raised = orders.All.Concat<IHasDomainEvents>(customers.All).Concat(carts.All)
            .SelectMany(aggregate => aggregate.PullDomainEvents())
            .ToList();

        // TODO Lab 28: the same as EfUnitOfWork — record the integration events in the (in-memory) outbox.
        _ = (outbox, integrationEvents);
        return events.DispatchAsync(raised, ct);
    }
}
