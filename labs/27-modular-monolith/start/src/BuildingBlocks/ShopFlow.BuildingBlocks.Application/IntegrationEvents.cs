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
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken ct = default) where TEvent : class;
}

/// <summary>
/// Lab 27: an in-process bus — the cheapest way to make modules talk ASYNCHRONOUSLY (the publisher does not know who
/// listens). Each subscriber runs in ITS OWN DI scope (its own DbContext, its own transaction) and a failing subscriber
/// does NOT fail the publisher: the order is already committed. The price: that event is then LOST, and so is an event
/// published while the process crashes. Lab 28 fixes both with an Outbox; Lab 29 replaces this bus with RabbitMQ.
/// </summary>
public sealed class InProcessIntegrationEventBus(IServiceScopeFactory scopes, ILogger<InProcessIntegrationEventBus>? logger = null)
    : IIntegrationEventBus
{
    private static readonly ConcurrentDictionary<Type, Type> HandlerTypes = new();

    private readonly ILogger _logger = logger ?? NullLogger<InProcessIntegrationEventBus>.Instance;

    public async Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken ct = default) where TEvent : class
    {
        var handlerType = HandlerTypes.GetOrAdd(typeof(TEvent), t => typeof(IIntegrationEventHandler<>).MakeGenericType(t));

        // One scope to discover the subscribers, then one fresh scope PER subscriber: modules never share a unit of work.
        int count;
        await using (var discovery = scopes.CreateAsyncScope())
            count = discovery.ServiceProvider.GetServices(handlerType).Count();

        for (var i = 0; i < count; i++)
        {
            await using var scope = scopes.CreateAsyncScope();
            var handler = (IIntegrationEventHandler<TEvent>)scope.ServiceProvider.GetServices(handlerType).ElementAt(i)!;
            try
            {
                await handler.HandleAsync(integrationEvent, ct);
            }
            catch (Exception ex)
            {
                // Swallowed on purpose: the publisher's work is done. Logged loudly — and lost (Lab 28: Outbox + retry).
                _logger.LogError(ex, "Integration event {Event} was NOT handled by {Handler}; it is lost",
                    typeof(TEvent).Name, handler.GetType().Name);
            }
        }
    }
}
