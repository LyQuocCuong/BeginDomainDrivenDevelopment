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
    InMemoryPromotionRepository promotions,
    IDomainEventDispatcher events,
    InMemoryIntegrationEventLog log,
    OrderingIntegrationEvents integrationEvents,
    IMessageBus? bus = null) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        var raised = orders.All.Concat<IHasDomainEvents>(customers.All).Concat(carts.All).Concat(promotions.All)
            .SelectMany(aggregate => aggregate.PullDomainEvents())
            .ToList();

        await events.DispatchAsync(raised, ct);

        var published = integrationEvents.ToIntegrationEvents(raised);
        log.Record(published);
        if (bus is not null)
            foreach (var integrationEvent in published)
                await bus.PublishAsync(integrationEvent);
    }
}
