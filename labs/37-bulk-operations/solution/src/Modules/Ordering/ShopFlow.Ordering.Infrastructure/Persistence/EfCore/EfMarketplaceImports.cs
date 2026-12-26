using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using ShopFlow.Ordering.Application.Orders.Marketplace;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>Lab 37: a received file. Plain rows, no behaviour — a staging table is infrastructure, not an aggregate.</summary>
public sealed class MarketplaceImport
{
    public Guid Id { get; init; }
    public required string Marketplace { get; init; }
    public CustomerId Account { get; init; }
    public DateTimeOffset ReceivedAt { get; init; }
}

public sealed class MarketplaceImportRow
{
    public Guid ImportId { get; init; }
    public int RowNo { get; init; }
    public required string OrderNo { get; init; }

    /// <summary>The order exactly as it came (jsonb).</summary>
    public required string Payload { get; init; }

    public ImportRowStatus Status { get; set; }
    public string? Problem { get; set; }
}

public sealed class EfMarketplaceImports(OrderingDbContext db) : IMarketplaceImports
{
    public async Task<Guid> ReceiveAsync(MarketplaceImportHeader header, IReadOnlyList<MarketplaceOrderRow> rows, DateTimeOffset receivedAt,
        CancellationToken ct = default)
    {
        var id = Guid.CreateVersion7(receivedAt);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Add(new MarketplaceImport { Id = id, Marketplace = header.Marketplace, Account = header.Account, ReceivedAt = receivedAt.ToUniversalTime() });
        await db.SaveChangesAsync(ct);

        // COPY: PostgreSQL's bulk protocol — ONE command that streams every row. No rule of the domain is skipped, because
        // these are not orders yet: just what the marketplace wrote.
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var copy = await connection.BeginBinaryImportAsync(
            """COPY ordering."MarketplaceImportRows" ("ImportId", "RowNo", "OrderNo", "Payload", "Status") FROM STDIN (FORMAT BINARY)""", ct))
        {
            for (var i = 0; i < rows.Count; i++)
            {
                await copy.StartRowAsync(ct);
                await copy.WriteAsync(id, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(i + 1, NpgsqlDbType.Integer, ct);
                await copy.WriteAsync(rows[i].OrderNo ?? "", NpgsqlDbType.Text, ct);
                await copy.WriteAsync(JsonSerializer.Serialize(rows[i]), NpgsqlDbType.Jsonb, ct);
                await copy.WriteAsync(nameof(ImportRowStatus.Pending), NpgsqlDbType.Varchar, ct);
            }
            await copy.CompleteAsync(ct);   // without this, disposing the writer rolls the COPY back
        }

        await transaction.CommitAsync(ct);
        return id;
    }

    public async Task<MarketplaceImportHeader?> FindAsync(Guid importId, CancellationToken ct = default) =>
        await db.Set<MarketplaceImport>().AsNoTracking().FirstOrDefaultAsync(i => i.Id == importId, ct) is { } import
            ? new MarketplaceImportHeader(import.Marketplace, import.Account)
            : null;

    private IQueryable<MarketplaceImportRow> Rows(Guid importId) => db.Set<MarketplaceImportRow>().Where(r => r.ImportId == importId);

    public async Task<IReadOnlyList<int>> PendingAfterAsync(Guid importId, int rowNo, int max, CancellationToken ct = default) =>
        await Rows(importId).Where(r => r.Status == ImportRowStatus.Pending && r.RowNo > rowNo)
            .OrderBy(r => r.RowNo).Take(max).Select(r => r.RowNo).ToListAsync(ct);

    // Tracked on purpose: RecordAsync changes these same rows, and the unit of work saves them with the orders.
    public async Task<IReadOnlyList<PendingMarketplaceRow>> PendingAsync(Guid importId, IReadOnlyCollection<int> rowNos, CancellationToken ct = default) =>
        (await Rows(importId).Where(r => r.Status == ImportRowStatus.Pending && rowNos.Contains(r.RowNo))
            .OrderBy(r => r.RowNo).ToListAsync(ct))
        .Select(r => new PendingMarketplaceRow(r.RowNo, JsonSerializer.Deserialize<MarketplaceOrderRow>(r.Payload)!)).ToList();

    public async Task RecordAsync(Guid importId, IReadOnlyCollection<ImportRowOutcome> outcomes, CancellationToken ct = default)
    {
        foreach (var outcome in outcomes)
        {
            var row = await db.Set<MarketplaceImportRow>().FindAsync([importId, outcome.RowNo], ct);   // already tracked: no query
            (row!.Status, row.Problem) = (outcome.Status, outcome.Problem);
        }
    }

    public async Task<MarketplaceImportReport?> ReportAsync(Guid importId, CancellationToken ct = default)
    {
        if (await FindAsync(importId, ct) is null) return null;

        var counts = await Rows(importId).GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, ct);
        var rejected = await Rows(importId).AsNoTracking().Where(r => r.Status == ImportRowStatus.Rejected)
            .OrderBy(r => r.RowNo).Select(r => new RejectedRow(r.RowNo, r.OrderNo, r.Problem!)).ToListAsync(ct);

        return new MarketplaceImportReport(importId, counts.Values.Sum(), counts.GetValueOrDefault(ImportRowStatus.Pending),
            counts.GetValueOrDefault(ImportRowStatus.Imported), counts.GetValueOrDefault(ImportRowStatus.Duplicate), rejected);
    }
}
