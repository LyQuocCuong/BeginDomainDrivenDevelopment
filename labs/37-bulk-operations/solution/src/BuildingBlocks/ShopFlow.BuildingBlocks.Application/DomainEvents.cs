using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application;

/// <summary>Reacts to one kind of domain event. Handlers live in the APPLICATION layer, never in the domain.</summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken ct = default);
}

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default);
}

/// <summary>
/// In-process dispatcher: every IDomainEventHandler&lt;T&gt; registered in DI for the event's runtime type.
/// Called by the application services AFTER the aggregate was saved ("commit, then dispatch"). The price: if the process
/// dies between the save and the dispatch, the event is lost — Lab 28 fixes that with the Outbox pattern.
/// Lab 14: same trick as <see cref="Dispatcher"/> — reflection once per event type, then typed calls.
/// </summary>
public sealed class DomainEventDispatcher(IServiceProvider services) : IDomainEventDispatcher
{
    private static readonly ConcurrentDictionary<Type, EventInvoker> Invokers = new();

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            var invoker = Invokers.GetOrAdd(domainEvent.GetType(),
                type => (EventInvoker)Activator.CreateInstance(typeof(EventInvoker<>).MakeGenericType(type))!);
            await invoker.InvokeAsync(domainEvent, services, ct);
        }
    }

    private abstract class EventInvoker
    {
        public abstract Task InvokeAsync(IDomainEvent domainEvent, IServiceProvider services, CancellationToken ct);
    }

    private sealed class EventInvoker<TEvent> : EventInvoker where TEvent : IDomainEvent
    {
        public override async Task InvokeAsync(IDomainEvent domainEvent, IServiceProvider services, CancellationToken ct)
        {
            foreach (var handler in services.GetServices<IDomainEventHandler<TEvent>>())
                await handler.HandleAsync((TEvent)domainEvent, ct);
        }
    }
}
