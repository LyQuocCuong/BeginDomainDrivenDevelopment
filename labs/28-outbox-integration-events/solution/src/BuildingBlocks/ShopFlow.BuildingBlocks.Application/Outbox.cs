using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// Lab 28 — one row of a module's OUTBOX table: an integration event that the module PROMISED to publish. It is written
/// by the unit of work in the SAME transaction as the aggregate that raised it, so "order saved" and "event recorded"
/// are one fact: both or neither. Publishing happens later (<see cref="OutboxProcessor{TStore}"/>), as often as needed.
/// </summary>
public sealed class OutboxMessage
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Guid Id { get; private set; }

    /// <summary>
    /// Insertion order, given by the database (identity column). The relay publishes in THIS order: two events of one
    /// SaveChanges share the same OccurredAt, and Guid v7 is only ordered to the millisecond.
    /// </summary>
    public long Sequence { get; private set; }

    /// <summary>"Namespace.TypeName, AssemblyName" — enough to deserialize, without pinning an assembly version.</summary>
    public string Type { get; private set; } = null!;

    /// <summary>The integration event as JSON: the PUBLIC contract, never the domain event.</summary>
    public string Content { get; private set; } = null!;

    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    private OutboxMessage() { }   // EF Core

    public static OutboxMessage From(object integrationEvent, DateTimeOffset occurredAt)
    {
        var type = integrationEvent.GetType();
        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(occurredAt),
            Type = $"{type.FullName}, {type.Assembly.GetName().Name}",
            Content = JsonSerializer.Serialize(integrationEvent, type, Json),
            OccurredAt = occurredAt,
        };
    }

    public object ToIntegrationEvent()
    {
        var type = System.Type.GetType(Type, throwOnError: true)!;
        return JsonSerializer.Deserialize(Content, type, Json)!;
    }

    public void MarkProcessed(DateTimeOffset at) => ProcessedAt = at;

    public void MarkFailed(Exception error)
    {
        Attempts++;
        LastError = error.Message.Length <= 2000 ? error.Message : error.Message[..2000];
    }
}

/// <summary>
/// Lab 28 — turns the domain events a module raised into the integration events it publishes. Domain events stay INSIDE
/// the module (rich, private, free to change); integration events are the PUBLIC, versioned contract (*.Contracts).
/// Most domain events are never published: <see cref="Map"/> returns null for them.
/// </summary>
public abstract class IntegrationEventMapper(TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <returns>The integration event to publish for this domain event, or null if other modules need not know.</returns>
    protected abstract object? Map(IDomainEvent domainEvent, DateTimeOffset now);

    public IReadOnlyList<OutboxMessage> ToOutboxMessages(IEnumerable<IDomainEvent> domainEvents)
    {
        var now = _clock.GetUtcNow();
        return domainEvents.Select(e => Map(e, now)).OfType<object>().Select(i => OutboxMessage.From(i, now)).ToList();
    }
}

/// <summary>Lab 28 — where a module keeps its outbox (its own table in its own schema, or a list in the fast tests).</summary>
public interface IOutboxStore
{
    /// <summary>Unpublished messages, in insertion order, that have not yet used up their attempts.</summary>
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, int maxAttempts, CancellationToken ct = default);

    /// <summary>Persists what the processor changed on the messages (ProcessedAt, Attempts, LastError).</summary>
    Task SaveChangesAsync(CancellationToken ct = default);
}

public sealed record OutboxOptions(TimeSpan PollingInterval, int BatchSize = 20, int MaxAttempts = 5)
{
    public static OutboxOptions Default { get; } = new(TimeSpan.FromSeconds(2));
}

/// <summary>
/// Lab 28 — the RELAY: reads pending outbox messages and publishes them on the bus. Delivery is AT-LEAST-ONCE: if the
/// process dies after publishing but before <c>MarkProcessed</c> is saved, the message is published again next time —
/// so every subscriber must be idempotent (Inventory's inbox). A message is never lost: it stays pending until a publish
/// succeeds, or until it used up <see cref="OutboxOptions.MaxAttempts"/> (then it waits for a human, with its LastError).
/// </summary>
/// <typeparam name="TStore">The outbox of ONE module — each module relays its own.</typeparam>
public sealed class OutboxProcessor<TStore>(
    TStore store, IIntegrationEventBus bus, OutboxOptions options, TimeProvider clock, ILogger<OutboxProcessor<TStore>>? logger = null)
    where TStore : IOutboxStore
{
    private readonly ILogger _logger = logger ?? NullLogger<OutboxProcessor<TStore>>.Instance;

    /// <returns>How many messages were published.</returns>
    public async Task<int> ProcessPendingAsync(CancellationToken ct = default)
    {
        var published = 0;
        foreach (var message in await store.GetPendingAsync(options.BatchSize, options.MaxAttempts, ct))
        {
            try
            {
                await bus.PublishAsync(message.ToIntegrationEvent(), ct);
                message.MarkProcessed(clock.GetUtcNow());
                published++;
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                message.MarkFailed(error);
                _logger.LogWarning(error, "Outbox message {Id} ({Type}) failed, attempt {Attempts}", message.Id, message.Type, message.Attempts);
                await store.SaveChangesAsync(ct);
                // Stop the batch: publishing the NEXT event of the same order (e.g. OrderCancelled) before this one
                // (OrderPlaced) would reach the subscribers out of order. The next poll starts again from this message.
                break;
            }

            // Saved after EACH message: a crash now re-publishes at most this one message, not the whole batch.
            await store.SaveChangesAsync(ct);
        }

        return published;
    }
}
