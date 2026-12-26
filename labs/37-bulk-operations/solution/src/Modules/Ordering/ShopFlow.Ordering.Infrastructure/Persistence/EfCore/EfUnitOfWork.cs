using ShopFlow.Ordering.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;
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

        outbox.Enroll(db);
        foreach (var integrationEvent in integrationEvents.ToIntegrationEvents(raised))
            await outbox.PublishAsync(integrationEvent);   // routed by its runtime type; NOT sent yet

        try
        {
            // COMMIT orders + envelopes in one transaction, THEN flush the envelopes to the broker.
            await outbox.SaveChangesAndFlushMessagesAsync(MultiFlushMode.AllowMultiples, ct);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            // Lab 18: someone else committed this aggregate after we loaded it. Nothing was written — not the order, not
            // its outgoing messages — and no event will be dispatched.
            throw new ConcurrencyConflictException(
                $"{conflict.Entries.Count} aggregate(s) were changed by another request since they were loaded.", conflict);
        }
        catch (DbUpdateException duplicate) when (duplicate.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: OrderConfiguration.MarketplaceReferenceIndex })
        {
            // Lab 37: another import stored the same marketplace order after we looked. Also a lost race, also nothing
            // written — and the same cure: look again. (Only THIS index: a duplicate e-mail is not a race.)
            throw new ConcurrencyConflictException("Another import has just stored one of these marketplace orders.", duplicate);
        }

        await events.DispatchAsync(raised, ct);
    }
}
