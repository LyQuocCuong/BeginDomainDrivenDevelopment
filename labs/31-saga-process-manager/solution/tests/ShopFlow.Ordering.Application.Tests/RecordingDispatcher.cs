using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Application.Tests;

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
