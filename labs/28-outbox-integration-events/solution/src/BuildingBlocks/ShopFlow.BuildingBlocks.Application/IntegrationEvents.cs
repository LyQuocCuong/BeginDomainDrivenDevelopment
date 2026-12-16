using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// Lab 27: reacts to an INTEGRATION event of ANOTHER module. The event type comes from that module's public
/// <c>*.Contracts</c> project (a plain record) — never from its domain. Compare with <see cref="IDomainEventHandler{TEvent}"/>,
/// which reacts to an event of the SAME module.
/// </summary>
public interface IIntegrationEventHandler<in TEvent> where TEvent : class
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken ct = default);
}

public interface IIntegrationEventBus
{
    /// <summary>
    /// Lab 28: non-generic — the outbox relay only knows the event as an <c>object</c> read back from JSON.
    /// Throws <see cref="IntegrationEventDeliveryException"/> if ANY subscriber failed, after giving every subscriber
    /// its chance: the relay then keeps the message and publishes it again (to all — the inbox skips those that are done).
    /// </summary>
    Task PublishAsync(object integrationEvent, CancellationToken ct = default);
}

public sealed class IntegrationEventDeliveryException(string eventType, IReadOnlyList<Exception> failures)
    : AggregateException($"{failures.Count} subscriber(s) of {eventType} failed.", failures);

/// <summary>
/// Lab 27: an in-process bus — the cheapest way to make modules talk ASYNCHRONOUSLY (the publisher does not know who
/// listens). Each subscriber runs in ITS OWN DI scope (its own DbContext, its own transaction).
/// Lab 28: a failing subscriber no longer disappears into a log line. The others still run, then the bus THROWS, so the
/// outbox relay keeps the message and retries it. The bus itself remembers nothing — durability is the outbox's job.
/// Lab 29 replaces this bus with RabbitMQ.
/// </summary>
public sealed class InProcessIntegrationEventBus(IServiceScopeFactory scopes, ILogger<InProcessIntegrationEventBus>? logger = null)
    : IIntegrationEventBus
{
    private static readonly ConcurrentDictionary<Type, Invoker> Invokers = new();

    private readonly ILogger _logger = logger ?? NullLogger<InProcessIntegrationEventBus>.Instance;

    public async Task PublishAsync(object integrationEvent, CancellationToken ct = default)
    {
        var invoker = Invokers.GetOrAdd(integrationEvent.GetType(),
            type => (Invoker)Activator.CreateInstance(typeof(Invoker<>).MakeGenericType(type))!);

        // One scope to discover the subscribers, then one fresh scope PER subscriber: modules never share a unit of work.
        int count;
        await using (var discovery = scopes.CreateAsyncScope())
            count = invoker.Subscribers(discovery.ServiceProvider).Count();

        var failures = new List<Exception>();
        for (var i = 0; i < count; i++)
        {
            await using var scope = scopes.CreateAsyncScope();
            var handler = invoker.Subscribers(scope.ServiceProvider).ElementAt(i);
            try
            {
                await invoker.InvokeAsync(handler, integrationEvent, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Integration event {Event} was NOT handled by {Handler}; it will be retried",
                    integrationEvent.GetType().Name, handler.GetType().Name);
                failures.Add(ex);
            }
        }

        if (failures.Count > 0)
            throw new IntegrationEventDeliveryException(integrationEvent.GetType().Name, failures);
    }

    // Lab 14's trick again: reflection once per event type, then typed calls.
    private abstract class Invoker
    {
        public abstract IEnumerable<object> Subscribers(IServiceProvider services);
        public abstract Task InvokeAsync(object handler, object integrationEvent, CancellationToken ct);
    }

    private sealed class Invoker<TEvent> : Invoker where TEvent : class
    {
        public override IEnumerable<object> Subscribers(IServiceProvider services) =>
            services.GetServices<IIntegrationEventHandler<TEvent>>()!;

        public override Task InvokeAsync(object handler, object integrationEvent, CancellationToken ct) =>
            ((IIntegrationEventHandler<TEvent>)handler).HandleAsync((TEvent)integrationEvent, ct);
    }
}
