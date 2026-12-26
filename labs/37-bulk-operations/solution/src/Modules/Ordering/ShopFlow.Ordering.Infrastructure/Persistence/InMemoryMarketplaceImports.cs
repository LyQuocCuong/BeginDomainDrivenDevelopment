using System.Collections.Concurrent;
using ShopFlow.Ordering.Application.Orders.Marketplace;

namespace ShopFlow.Ordering.Infrastructure.Persistence;

/// <summary>Lab 37: the staging area in memory (fast tests). Outcomes count at once — there is no transaction to wait for.</summary>
public sealed class InMemoryMarketplaceImports : IMarketplaceImports
{
    private sealed record Import(MarketplaceImportHeader Header, IReadOnlyList<MarketplaceOrderRow> Rows,
        ConcurrentDictionary<int, ImportRowOutcome> Outcomes);

    private readonly ConcurrentDictionary<Guid, Import> _imports = new();

    public Task<Guid> ReceiveAsync(MarketplaceImportHeader header, IReadOnlyList<MarketplaceOrderRow> rows, DateTimeOffset receivedAt,
        CancellationToken ct = default)
    {
        var id = Guid.CreateVersion7(receivedAt);
        _imports[id] = new Import(header, [.. rows], new());
        return Task.FromResult(id);
    }

    public Task<MarketplaceImportHeader?> FindAsync(Guid importId, CancellationToken ct = default) =>
        Task.FromResult(_imports.GetValueOrDefault(importId)?.Header);

    private IEnumerable<PendingMarketplaceRow> Pending(Guid importId) =>
        _imports.TryGetValue(importId, out var import)
            ? import.Rows.Select((row, i) => new PendingMarketplaceRow(i + 1, row)).Where(r => !import.Outcomes.ContainsKey(r.RowNo))
            : [];

    public Task<IReadOnlyList<int>> PendingAfterAsync(Guid importId, int rowNo, int max, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<int>>([.. Pending(importId).Select(r => r.RowNo).Where(n => n > rowNo).Take(max)]);

    public Task<IReadOnlyList<PendingMarketplaceRow>> PendingAsync(Guid importId, IReadOnlyCollection<int> rowNos, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PendingMarketplaceRow>>([.. Pending(importId).Where(r => rowNos.Contains(r.RowNo))]);

    public Task RecordAsync(Guid importId, IReadOnlyCollection<ImportRowOutcome> outcomes, CancellationToken ct = default)
    {
        foreach (var outcome in outcomes) _imports[importId].Outcomes[outcome.RowNo] = outcome;
        return Task.CompletedTask;
    }

    public Task<MarketplaceImportReport?> ReportAsync(Guid importId, CancellationToken ct = default)
    {
        if (!_imports.TryGetValue(importId, out var import)) return Task.FromResult<MarketplaceImportReport?>(null);
        int Count(ImportRowStatus status) => import.Outcomes.Values.Count(o => o.Status == status);
        return Task.FromResult<MarketplaceImportReport?>(new MarketplaceImportReport(importId, import.Rows.Count,
            import.Rows.Count - import.Outcomes.Count, Count(ImportRowStatus.Imported), Count(ImportRowStatus.Duplicate),
            [.. import.Outcomes.Values.Where(o => o.Status == ImportRowStatus.Rejected).OrderBy(o => o.RowNo)
                .Select(o => new RejectedRow(o.RowNo, import.Rows[o.RowNo - 1].OrderNo, o.Problem!))]));
    }
}
