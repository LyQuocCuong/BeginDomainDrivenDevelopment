namespace ShopFlow.Ordering.Infrastructure.Messaging;

/// <summary>
/// Lab 29: the integration events the in-memory unit of work handed over — what a fast test without a Wolverine host
/// can assert on ("would have been published"). Not a delivery mechanism.
/// </summary>
public sealed class InMemoryIntegrationEventLog
{
    private readonly Lock _gate = new();
    private readonly List<object> _published = [];

    public IReadOnlyList<object> Published
    {
        get { lock (_gate) return [.. _published]; }
    }

    internal void Record(IEnumerable<object> integrationEvents)
    {
        lock (_gate) _published.AddRange(integrationEvents);
    }
}
