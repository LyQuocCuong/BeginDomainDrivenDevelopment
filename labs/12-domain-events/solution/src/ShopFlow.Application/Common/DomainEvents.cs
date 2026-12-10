using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Domain.Common;

namespace ShopFlow.Application.Common;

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
/// In-process dispatcher: finds every IDomainEventHandler&lt;T&gt; registered in DI for the event's runtime type.
/// Called by the application services AFTER the aggregate was saved ("commit, then dispatch"):
/// no confirmation e-mail for an order that failed to save. The price: if the process dies between the save and
/// the dispatch, the e-mail is lost — Lab 28 fixes that with the Outbox pattern.
/// </summary>
public sealed class DomainEventDispatcher(IServiceProvider services) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
            foreach (var handler in services.GetServices(handlerType))
                await (Task)handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))!
                    .Invoke(handler, [domainEvent, ct])!;
        }
    }
}
