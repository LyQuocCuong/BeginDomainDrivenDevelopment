using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Outbox;

/// <summary>Lab 28: the Ordering module's outbox — its own interface, so another module's outbox never collides in DI.</summary>
public interface IOrderingOutbox : IOutboxStore;

/// <summary>Lab 28: ordering."OutboxMessages", in Ordering's database and schema — written by <see cref="EfUnitOfWork"/>.</summary>
internal sealed class EfOrderingOutbox(OrderingDbContext db) : IOrderingOutbox
{
    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, int maxAttempts, CancellationToken ct = default) =>
        await db.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.Attempts < maxAttempts)
            .OrderBy(m => m.Sequence)
            .Take(batchSize)
            .ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

/// <summary>Lab 28: the outbox of the fast tests — a list. No transaction, but the same relay and the same rules.</summary>
public sealed class InMemoryOrderingOutbox : IOrderingOutbox
{
    private readonly Lock _gate = new();
    private readonly List<OutboxMessage> _messages = [];

    public IReadOnlyList<OutboxMessage> All
    {
        get { lock (_gate) return [.. _messages]; }
    }

    public void Add(IEnumerable<OutboxMessage> messages)
    {
        lock (_gate) _messages.AddRange(messages);
    }

    public Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, int maxAttempts, CancellationToken ct = default)
    {
        lock (_gate)
            return Task.FromResult<IReadOnlyList<OutboxMessage>>(_messages
                .Where(m => m.ProcessedAt == null && m.Attempts < maxAttempts)   // the list keeps insertion order
                .Take(batchSize)
                .ToList());
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;   // the objects ARE the storage
}
