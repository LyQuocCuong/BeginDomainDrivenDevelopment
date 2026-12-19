using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// Lab 27: reacts to an INTEGRATION event of ANOTHER module. The event type comes from that module's public
/// <c>*.Contracts</c> project (a plain record) — never from its domain. Compare with <see cref="IDomainEventHandler{TEvent}"/>,
/// which reacts to an event of the SAME module.
/// Lab 29: Wolverine calls these handlers when a message arrives from RabbitMQ (the module includes them explicitly in
/// Wolverine's discovery). The interface keeps Application free of Wolverine: a handler is a plain class.
/// </summary>
public interface IIntegrationEventHandler<in TEvent> where TEvent : class
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken ct = default);
}

/// <summary>
/// Lab 31 — a COMMAND another module sends us: it ASKS (reserve this stock), where an event TELLS (an order was placed).
/// Exactly one module handles it. The reply (made / refused…) goes back to the sender as a message — the handler only
/// returns it; the messaging infrastructure (Wolverine) sends it. Delivered at least once: the handler must be idempotent.
/// </summary>
public interface IIntegrationCommandHandler<in TCommand, TReply> where TCommand : class where TReply : class
{
    Task<TReply> HandleAsync(TCommand command, CancellationToken ct = default);
}

/// <summary>Lab 31: a command with no reply (release this stock — the sender does not wait for an answer).</summary>
public interface IIntegrationCommandHandler<in TCommand> where TCommand : class
{
    Task HandleAsync(TCommand command, CancellationToken ct = default);
}

/// <summary>
/// Lab 28 — which domain events other modules hear about, and in which PUBLIC shape. Domain events stay INSIDE the module
/// (rich, private, free to change); integration events are the PUBLIC, versioned contract (*.Contracts).
/// Lab 29: the unit of work hands the result to Wolverine's outbox (same transaction), which delivers it through RabbitMQ.
/// </summary>
public abstract class IntegrationEventMapper(TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <returns>The integration event to publish for this domain event, or null if other modules need not know.</returns>
    protected abstract object? Map(IDomainEvent domainEvent, DateTimeOffset now);

    public IReadOnlyList<object> ToIntegrationEvents(IEnumerable<IDomainEvent> domainEvents)
    {
        var now = _clock.GetUtcNow();
        return domainEvents.Select(e => Map(e, now)).OfType<object>().ToList();
    }
}
