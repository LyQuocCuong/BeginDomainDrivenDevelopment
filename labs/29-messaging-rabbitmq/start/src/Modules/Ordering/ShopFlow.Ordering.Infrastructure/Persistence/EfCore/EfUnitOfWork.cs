using ShopFlow.Ordering.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Orders;
using Wolverine.EntityFrameworkCore;
using Wolverine.Runtime;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>
/// The Unit of Work of a request: ONE SaveChanges = ONE transaction for every aggregate the DbContext tracks.
/// Lab 28 wrote the integration events to our own outbox table in that transaction. Lab 29 hands them to WOLVERINE'S
/// outbox instead: <see cref="IDbContextOutbox"/> enrolls in the DbContext's transaction, stores the outgoing messages in
/// wolverine."wolverine_outgoing_envelopes" together with the orders, and sends them to RabbitMQ only AFTER the commit —
/// retrying in the background until the broker accepts them. Same idea, maintained by someone else.
/// </summary>
public sealed class EfUnitOfWork(
    OrderingDbContext db, IDomainEventDispatcher events, OrderingIntegrationEvents integrationEvents, IDbContextOutbox outbox)
    : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        // Pull BEFORE saving: the outgoing messages must be part of THIS transaction. A handler of these events may change
        // another aggregate and call SaveChangesAsync again (nested unit of work) — hence MultiFlushMode.AllowMultiples.
        var raised = db.ChangeTracker.Entries<IHasDomainEvents>()
            .SelectMany(entry => entry.Entity.PullDomainEvents())
            .ToList();

        // TODO Lab 29: hand the integration events to Wolverine's outbox IN this transaction:
        //   1. outbox.Enroll(db)
        //   2. outbox.PublishAsync(e) for each of integrationEvents.ToIntegrationEvents(raised)   (stored, not sent yet)
        //   3. replace db.SaveChangesAsync below by outbox.SaveChangesAndFlushMessagesAsync(MultiFlushMode.AllowMultiples, ct)
        //      — commit orders + envelopes together, THEN send. Today the events are simply lost.
        _ = (integrationEvents, outbox, MultiFlushMode.AllowMultiples);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            // Lab 18: someone else committed this aggregate after we loaded it. Nothing was written — not the order, not
            // its outgoing messages — and no event will be dispatched.
            throw new ConcurrencyConflictException(
                $"{conflict.Entries.Count} aggregate(s) were changed by another request since they were loaded.", conflict);
        }

        await events.DispatchAsync(raised, ct);
    }
}
