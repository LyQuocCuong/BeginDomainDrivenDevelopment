namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>
/// An entity that is the root of an aggregate. It RECORDS the domain events of what happened to it; it never
/// dispatches them. The application layer pulls them after the aggregate was saved (Jimmy Bogard's
/// "collect, then dispatch" — instead of Udi Dahan's static DomainEvents.Raise that runs handlers immediately).
/// </summary>
public abstract class AggregateRoot<TId>(TId id) : Entity<TId>(id), IHasDomainEvents
    where TId : struct, IEquatable<TId>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    /// <summary>Hands the recorded events over (once) and forgets them.</summary>
    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }
}
