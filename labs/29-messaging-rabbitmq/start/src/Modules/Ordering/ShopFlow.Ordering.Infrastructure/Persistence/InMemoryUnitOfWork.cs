using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Infrastructure.Messaging;
using Wolverine;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>
/// Unit of Work for the in-memory adapters (fast tests): objects are "stored" as soon as they are added, so there is
/// nothing to write and NO transaction — hence no outbox either. The integration events are recorded in the
/// <see cref="InMemoryIntegrationEventLog"/> and, inside a Wolverine host, published in process AFTER the "commit"
/// (local queues, not durable: fine for tests, never for real data).
/// </summary>
public sealed class InMemoryUnitOfWork(
    InMemoryOrderRepository orders,
    InMemoryCustomerRepository customers,
    InMemoryCartRepository carts,
    IDomainEventDispatcher events,
    InMemoryIntegrationEventLog log,
    OrderingIntegrationEvents integrationEvents,
    IMessageBus? bus = null) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        var raised = orders.All.Concat<IHasDomainEvents>(customers.All).Concat(carts.All)
            .SelectMany(aggregate => aggregate.PullDomainEvents())
            .ToList();

        await events.DispatchAsync(raised, ct);

        // TODO Lab 29: map the domain events (integrationEvents.ToIntegrationEvents(raised)), record them in the log,
        // and — when there is a bus (inside a Wolverine host) — publish each one: bus.PublishAsync(integrationEvent).
        _ = (log, integrationEvents, bus);
    }
}
