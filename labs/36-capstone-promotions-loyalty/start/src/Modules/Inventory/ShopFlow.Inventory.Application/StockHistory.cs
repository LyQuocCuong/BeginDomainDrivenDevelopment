using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

/// <summary>
/// Lab 32 — "why is the stock of this SKU 7?" The answer is the stream itself: every event, in order, with the numbers
/// after it. The handler REPLAYS the stream one event at a time with the aggregate's own Apply, so the history and
/// the current stock can never disagree — they are the same fold.
/// </summary>
public sealed record GetStockHistoryQuery(string Sku) : IQuery<StockHistory?>;

public sealed record StockHistory(string Sku, int OnHand, int Reserved, int Available, IReadOnlyList<StockHistoryEntry> Entries);

/// <param name="Version">The event's place in the stream (1 = the first).</param>
/// <param name="Change">What the event did, in words an accountant reads.</param>
public sealed record StockHistoryEntry(
    long Version, DateTimeOffset RecordedAt, string Event, string Change, int OnHand, int Reserved, int Available);

public sealed class GetStockHistoryHandler(IStockEventLog events) : IQueryHandler<GetStockHistoryQuery, StockHistory?>
{
    public async Task<StockHistory?> HandleAsync(GetStockHistoryQuery query, CancellationToken ct = default)
    {
        if (!Sku.IsValid(query.Sku)) return null;
        var sku = new Sku(query.Sku);
        var stream = await events.ReadStreamAsync(sku, ct);
        if (stream.Count == 0) return null;

        var item = StockItem.Track(sku);
        var entries = new List<StockHistoryEntry>(stream.Count);
        foreach (var recorded in stream)
        {
            item.LoadFromHistory([recorded.Event]);
            entries.Add(new StockHistoryEntry(recorded.Version, recorded.RecordedAt, recorded.Event.GetType().Name,
                Describe(recorded.Event), item.OnHand, item.Reserved, item.Available));
        }
        return new StockHistory(sku.Value, item.OnHand, item.Reserved, item.Available, entries);
    }

    private static string Describe(IDomainEvent domainEvent) => domainEvent switch
    {
        StockReceived e => $"+{e.Quantity} received",
        StockReserved e => $"{e.Quantity} reserved for order {Short(e.OrderId)}"
                           + (e.HoldUntil is { } until ? $" until {until:yyyy-MM-dd HH:mm}" : " until shipped"),
        StockReservationConfirmed e => $"{e.Quantity} kept for paid order {Short(e.OrderId)}",
        ReservationReleased e => $"{e.Quantity} released by order {Short(e.OrderId)} ({e.Reason})",
        StockAdjusted e => $"{e.Delta:+#;-#} adjusted ({e.Reason})",
        _ => domainEvent.GetType().Name,
    };

    private static string Short(Guid orderId) => orderId.ToString()[..8];
}
