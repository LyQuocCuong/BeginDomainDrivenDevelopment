namespace ShopFlow.Domain.Common;

/// <summary>
/// An entity that is the root of an aggregate. It RECORDS the domain events of what happened to it; it never
/// dispatches them. The application layer pulls them after the aggregate was saved (Jimmy Bogard's
/// "collect, then dispatch" — instead of Udi Dahan's static DomainEvents.Raise that runs handlers immediately).
/// </summary>
public abstract class AggregateRoot<TId>(TId id) : Entity<TId>(id)
    where TId : struct, IEquatable<TId>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // TODO Lab 12: record the event (do NOT dispatch it here).
    protected void Raise(IDomainEvent domainEvent) => throw new NotImplementedException("TODO Lab 12");

    /// <summary>Hands the recorded events over (once) and forgets them.</summary>
    // TODO Lab 12: return a COPY of the recorded events and clear the list (each event is handed over once).
    public IReadOnlyList<IDomainEvent> PullDomainEvents() => throw new NotImplementedException("TODO Lab 12");
}
