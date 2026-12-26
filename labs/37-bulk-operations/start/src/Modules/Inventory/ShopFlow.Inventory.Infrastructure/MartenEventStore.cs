using System.Text.Json;
using JasperFx;
using JasperFx.Events;
using JasperFx.Events.Projections;
using Marten;
using Marten.Exceptions;
using Marten.Services.Json.Transformations.SystemTextJson;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;
using Weasel.Core;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 32 — the Inventory module's event store: Marten on the SAME PostgreSQL, in the module's own "inventory" schema
/// (tables inventory.mt_events, inventory.mt_streams, plus one table per document type: the snapshots and the inbox).
/// One stream per SKU, keyed by the SKU itself.
/// </summary>
public static class InventoryEventStore
{
    public const string Schema = "inventory";

    public static void Configure(StoreOptions opts, string connectionString)
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = Schema;

        // Development: Marten creates and updates its tables when it first needs them. Production: generate the SQL
        // and review it (`dotnet run -- db-patch`), like EF Core migrations.
        opts.AutoCreateSchemaObjects = AutoCreate.CreateOrUpdate;

        opts.Events.StreamIdentity = StreamIdentity.AsString;   // the stream key is the SKU: "IP16-128"
        opts.UseSystemTextJsonForSerialization(EnumStorage.AsString, Casing.CamelCase);

        // The event TYPE NAMES are stored with every event: they are part of the schema. Map them explicitly, so that
        // renaming a C# class does not orphan every event already written under the old name.
        opts.Events.MapEventType<StockReceived>("stock_received");
        opts.Events.MapEventType<StockReserved>("stock_reserved");
        opts.Events.MapEventType<StockReservationConfirmed>("stock_reservation_confirmed");
        opts.Events.MapEventType<ReservationReleased>("reservation_released");

        // VERSIONING. StockAdjusted v2 is written under a NEW name; every v1 event ("stock_adjusted": a single
        // "quantity", no reason) is UPCAST into the v2 shape while it is read. The stored JSON is never touched.
        opts.Events.MapEventType<StockAdjusted>("stock_adjusted_v2");
        opts.Events.Upcast<StockAdjusted>(StockAdjustedV1.TypeName, JsonTransformations.Upcast(StockAdjustedV1.Upcast));

        opts.Schema.For<StockSnapshot>().Identity(s => s.Sku);

        // Lab 33: the read side. INLINE = in the events' transaction; ASYNC = by the async daemon, a moment later.
        opts.Projections.Add(new StockLevelMartenProjection(), ProjectionLifecycle.Inline);
        opts.Projections.Add(new StockActivityMartenProjection(), ProjectionLifecycle.Async);
        opts.Schema.For<InventoryInboxRecord>();
    }

    /// <summary>
    /// Development and tests: creates the tables now (instead of on first use) and writes the demo stock once — the
    /// first event of each demo SKU's stream. Running it twice, or from two hosts at once, adds nothing.
    /// </summary>
    public static async Task PrepareAsync(IDocumentStore store, CancellationToken ct = default)
    {
        await store.Storage.ApplyAllConfiguredChangesToDatabaseAsync();

        await using var session = store.LightweightSession();
        foreach (var (sku, onHand) in DemoStock.Items)
            if (await session.Events.FetchStreamStateAsync(sku, ct) is null)
                session.Events.StartStream(sku, new StockReceived(sku, onHand));
        try
        {
            await session.SaveChangesAsync(ct);
        }
        catch (Exception collision) when (IsStreamCollision(collision))
        {
            // Another host wrote the demo stock at the same moment: it is there, which is all we wanted.
        }

        // Lab 33: a database from Lab 32 has streams but no StockLevelView yet — an inline projection only sees NEW
        // events. Rebuild it once from the whole history.
        await using var query = store.QuerySession();
        if (!await query.Query<StockLevelView>().AnyAsync(ct) && await query.Events.QueryAllRawEvents().AnyAsync(ct))
        {
            using var daemon = await store.BuildProjectionDaemonAsync();
            await daemon.RebuildProjectionAsync(StockLevelMartenProjection.ProjectionName, ct);
        }
    }

    /// <summary>StartStream on a key that exists. Marten 9 throws its own type, not (yet) the JasperFx one: both.</summary>
    internal static bool IsStreamCollision(Exception exception) =>
        exception is Marten.Exceptions.ExistingStreamIdCollisionException or JasperFx.Events.ExistingStreamIdCollisionException;
}

/// <summary>Lab 32: how StockAdjusted looked before reasons were required — kept only to read the old events.</summary>
internal static class StockAdjustedV1
{
    public const string TypeName = "stock_adjusted";

    // v1: { "sku": "IP16-128", "quantity": -3 }  (quantity = the signed difference)
    // v2: { "sku": "IP16-128", "delta": -3, "reason": "Unspecified" }
    public static StockAdjusted Upcast(JsonDocument v1) => new(
        v1.RootElement.GetProperty("sku").GetString()!,
        v1.RootElement.GetProperty("quantity").GetInt32(),
        AdjustmentReason.Unspecified);
}

/// <summary>Lab 28's inbox as a Marten document — saved in the SAME transaction as the events it protects.</summary>
public sealed record InventoryInboxRecord(string Id, Guid EventId, string Handler, DateTimeOffset HandledAt)
{
    public static string IdFor(Guid eventId, string handler) => $"{handler}/{eventId}";
}

internal sealed class MartenStockEventStore(IDocumentSession session) : IStockEventStore
{
    public async Task<IReadOnlyList<RecordedStockEvent>> ReadAsync(string sku, long afterVersion, CancellationToken ct = default)
    {
        var events = await session.Events.FetchStreamAsync(sku, fromVersion: afterVersion + 1, token: ct);
        return events.Select(e => new RecordedStockEvent(e.Version, e.Timestamp, (IDomainEvent)e.Data, e.Sequence)).ToList();
    }

    public Task<StockSnapshot?> FindSnapshotAsync(string sku, CancellationToken ct = default) =>
        session.LoadAsync<StockSnapshot>(sku, ct);

    public void Append(string sku, long expectedVersion, IReadOnlyList<IDomainEvent> events)
    {
        var data = events.Cast<object>().ToArray();
        if (expectedVersion == 0)
            session.Events.StartStream(sku, data);   // fails on commit if the stream already exists
        else
            // Marten's expected version is the one the stream must have AFTER these events — i.e. it is still at
            // expectedVersion when they are appended. Another writer got there first → the transaction is aborted.
            session.Events.Append(sku, expectedVersion + data.Length, data);
    }

    public void Store(StockSnapshot snapshot) => session.Store(snapshot);

    public async Task CommitAsync(CancellationToken ct = default)
    {
        try
        {
            await session.SaveChangesAsync(ct);
        }
        catch (Exception conflict) when (conflict is ConcurrencyException or DocumentAlreadyExistsException
                                         || InventoryEventStore.IsStreamCollision(conflict))
        {
            throw new ConcurrencyConflictException("A stock stream (or the inbox) was written by someone else meanwhile.", conflict);
        }
    }
}

/// <summary>Lab 28 inbox on Marten. A duplicate that slips past the check fails on the document's id at commit.</summary>
internal sealed class MartenInventoryInbox(IDocumentSession session, TimeProvider clock) : IInventoryInbox
{
    public async Task<bool> TryStartAsync(Guid eventId, string handler, CancellationToken ct = default)
    {
        var id = InventoryInboxRecord.IdFor(eventId, handler);
        if (await session.LoadAsync<InventoryInboxRecord>(id, ct) is not null)
            return false;

        session.Insert(new InventoryInboxRecord(id, eventId, handler, clock.GetUtcNow()));
        return true;
    }
}
