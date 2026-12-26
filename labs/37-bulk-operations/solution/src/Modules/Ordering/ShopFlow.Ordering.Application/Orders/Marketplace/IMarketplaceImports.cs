using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Application.Orders.Marketplace;

/// <summary>One order as the marketplace wrote it — nothing checked yet.</summary>
public sealed record MarketplaceOrderRow(string OrderNo, string BuyerEmail, IReadOnlyList<PlaceOrderLine> Lines);

/// <summary>A row of a received file, waiting to become an order.</summary>
public sealed record PendingMarketplaceRow(int RowNo, MarketplaceOrderRow Order);

public sealed record MarketplaceImportHeader(string Marketplace, CustomerId Account);

public enum ImportRowStatus { Pending, Imported, Duplicate, Rejected }

/// <param name="Problem">Why it was rejected; null otherwise.</param>
public sealed record ImportRowOutcome(int RowNo, ImportRowStatus Status, string? Problem = null);

public sealed record RejectedRow(int RowNo, string OrderNo, string Problem);

public sealed record MarketplaceImportReport(Guid ImportId, int Rows, int Pending, int Imported, int Duplicates,
    IReadOnlyList<RejectedRow> Rejected);

/// <summary>
/// Lab 37 — port of the STAGING area: the file is stored as it came, fast and without judging it; the orders are made from
/// it later, chunk by chunk, by the domain. A row remembers what became of it, so an import that stopped halfway goes on
/// where it was.
/// </summary>
public interface IMarketplaceImports
{
    /// <summary>Stores a whole file in its own transaction: all rows or none.</summary>
    Task<Guid> ReceiveAsync(MarketplaceImportHeader header, IReadOnlyList<MarketplaceOrderRow> rows, DateTimeOffset receivedAt,
        CancellationToken ct = default);

    Task<MarketplaceImportHeader?> FindAsync(Guid importId, CancellationToken ct = default);

    /// <summary>Numbers of the next rows still pending, in file order, after <paramref name="rowNo"/>.</summary>
    Task<IReadOnlyList<int>> PendingAfterAsync(Guid importId, int rowNo, int max, CancellationToken ct = default);

    /// <summary>Those of the given rows that are still pending.</summary>
    Task<IReadOnlyList<PendingMarketplaceRow>> PendingAsync(Guid importId, IReadOnlyCollection<int> rowNos, CancellationToken ct = default);

    /// <summary>Marks the rows — saved by the unit of work, in the SAME transaction as the orders made from them.</summary>
    Task RecordAsync(Guid importId, IReadOnlyCollection<ImportRowOutcome> outcomes, CancellationToken ct = default);

    Task<MarketplaceImportReport?> ReportAsync(Guid importId, CancellationToken ct = default);
}
