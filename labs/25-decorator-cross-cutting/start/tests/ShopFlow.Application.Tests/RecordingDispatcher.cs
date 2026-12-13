using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;

namespace ShopFlow.Application.Tests;

/// <summary>Test double: remembers what would have been dispatched.</summary>
public sealed class RecordingDispatcher : IDomainEventDispatcher
{
    public List<IDomainEvent> Dispatched { get; } = [];

    public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default)
    {
        Dispatched.AddRange(domainEvents);
        return Task.CompletedTask;
    }
}
