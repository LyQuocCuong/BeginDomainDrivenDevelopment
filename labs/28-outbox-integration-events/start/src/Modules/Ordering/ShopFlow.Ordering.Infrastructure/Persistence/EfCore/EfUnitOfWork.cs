using ShopFlow.Ordering.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>
/// The Unit of Work of a request: ONE SaveChanges = ONE transaction for every aggregate the DbContext tracks.
/// Lab 28 — the TRANSACTIONAL OUTBOX: the integration events those aggregates imply are added to ordering."OutboxMessages"
/// BEFORE SaveChanges, so the orders and the promise to tell other modules are committed together — or not at all.
/// Nothing is published here: <see cref="OutboxProcessor{TStore}"/> relays the rows later, again and again until it works.
/// The domain events are still dispatched inside the module after the commit (Lab 16), as before.
/// </summary>
public sealed class EfUnitOfWork(OrderingDbContext db, IDomainEventDispatcher events, OrderingIntegrationEvents integrationEvents)
    : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        // Pull BEFORE saving: the outbox rows must be part of THIS SaveChanges. A handler of these events may change
        // another aggregate and call SaveChangesAsync again (nested unit of work); these events are then already gone
        // and can never be dispatched — or written to the outbox — twice.
        var raised = db.ChangeTracker.Entries<IHasDomainEvents>()
            .SelectMany(entry => entry.Entity.PullDomainEvents())
            .ToList();

        // TODO Lab 28: add the integration events of `raised` to db.OutboxMessages HERE, before SaveChangesAsync,
        //              so the order and the promise to publish are ONE transaction (integrationEvents.ToOutboxMessages).
        _ = integrationEvents;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            // Lab 18: someone else committed this aggregate after we loaded it. Nothing was written (one transaction) —
            // not the order, not its outbox rows — and no event will be dispatched.
            throw new ConcurrencyConflictException(
                $"{conflict.Entries.Count} aggregate(s) were changed by another request since they were loaded.", conflict);
        }

        await events.DispatchAsync(raised, ct);
    }
}
