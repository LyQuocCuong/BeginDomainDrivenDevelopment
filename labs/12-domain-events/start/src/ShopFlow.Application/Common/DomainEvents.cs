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
    // TODO Lab 12: for each event, build IDomainEventHandler<TheEventsRuntimeType> (MakeGenericType), get ALL such
    //              handlers from `services` (GetServices) and await HandleAsync on each (reflection: GetMethod + Invoke).
    public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default) =>
        throw new NotImplementedException("TODO Lab 12");
}
