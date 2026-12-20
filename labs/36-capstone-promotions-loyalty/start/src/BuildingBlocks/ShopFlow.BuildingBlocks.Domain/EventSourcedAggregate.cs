namespace ShopFlow.BuildingBlocks.Domain;

/// <summary>
/// Lab 32 — an aggregate whose state is NOT stored: only its events are. The current state is the FOLD of the events
/// (start empty, apply each event in order). Two kinds of methods, never mixed:
/// <list type="bullet">
///   <item><b>Decisions</b> (Receive, Reserve, …): check the rules against the current state, then <see cref="Raise"/>
///   an event. They may refuse. Nothing changes state except through an event.</item>
///   <item><b><see cref="Apply"/></b>: changes state from ONE event. It never checks a rule and never throws for a valid
///   event: an event is a fact that already happened, possibly under rules that no longer exist. Replaying last year's
///   history must give last year's numbers.</item>
/// </list>
/// <see cref="Version"/> counts the events applied; <see cref="PersistedVersion"/> is the version the aggregate was
/// loaded at — the EXPECTED version the event store checks when the new events are appended (optimistic concurrency).
/// </summary>
public abstract class EventSourcedAggregate : IHasDomainEvents
{
    private readonly List<IDomainEvent> _pending = [];

    /// <summary>Number of events applied: those loaded from the store plus those raised since.</summary>
    public long Version { get; private set; }

    /// <summary>The stream's version when this instance was loaded (0 = a new stream).</summary>
    public long PersistedVersion => Version - _pending.Count;

    /// <summary>The events raised since the aggregate was loaded — what the store will append.</summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _pending.AsReadOnly();

    /// <summary>A decision was made: apply its event and remember it for the store.</summary>
    protected void Raise(IDomainEvent domainEvent)
    {
        Apply(domainEvent);
        Version++;
        _pending.Add(domainEvent);
    }

    /// <summary>Changes the state from one event. Facts only: no rule, no clock, no I/O.</summary>
    protected abstract void Apply(IDomainEvent domainEvent);

    /// <summary>Rebuilds the state from stored events (all of them, or those after a snapshot).</summary>
    public void LoadFromHistory(IEnumerable<IDomainEvent> history)
    {
        if (_pending.Count > 0)
            throw new InvalidOperationException("History is loaded before new events are raised, never after.");
        foreach (var domainEvent in history)
        {
            Apply(domainEvent);
            Version++;
        }
    }

    /// <summary>For a state restored from a snapshot taken at <paramref name="version"/>.</summary>
    protected void RestoreVersion(long version) => Version = version;

    /// <summary>After the store appended the events: they are history now, no longer pending.</summary>
    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        var events = _pending.ToList();
        _pending.Clear();
        return events;
    }
}
