namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// Lab 28 — one row of a module's INBOX table: "handler H has already handled integration event E". Written in the SAME
/// transaction as the handler's own changes, so "stock reserved" and "event E handled" are one fact. When the outbox
/// delivers E again (at-least-once), the handler finds the row and does nothing: an IDEMPOTENT CONSUMER.
/// The key is (EventId, Handler): two handlers of the same module may each handle E once.
/// </summary>
public sealed class InboxMessage
{
    public Guid EventId { get; private set; }
    public string Handler { get; private set; } = null!;
    public DateTimeOffset ProcessedAt { get; private set; }

    private InboxMessage() { }   // EF Core

    public InboxMessage(Guid eventId, string handler, DateTimeOffset processedAt)
    {
        EventId = eventId;
        Handler = handler;
        ProcessedAt = processedAt;
    }
}
