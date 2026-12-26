using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Orders.Marketplace;

public static class MarketplaceImportErrors
{
    public static readonly Error NotFound = Error.NotFound("marketplace.import_not_found", "There is no such import.");
}

/// <summary>Lab 37: makes orders from the pending rows of an import. Safe to send again: it continues, it never doubles.</summary>
public sealed record ProcessMarketplaceImportCommand(Guid ImportId) : ICommand<Result<MarketplaceImportReport>>;

public sealed class ProcessMarketplaceImportHandler(IMarketplaceImports imports, IIsolatedDispatcher dispatcher)
    : ICommandHandler<ProcessMarketplaceImportCommand, Result<MarketplaceImportReport>>
{
    public const int ChunkSize = 100;

    public async Task<Result<MarketplaceImportReport>> HandleAsync(ProcessMarketplaceImportCommand command, CancellationToken ct = default)
    {
        if (await imports.FindAsync(command.ImportId, ct) is null) return MarketplaceImportErrors.NotFound;

        // Always AFTER the last row seen: a chunk that could not be saved stays pending for the next run, and never loops.
        var after = 0;
        while (await imports.PendingAfterAsync(command.ImportId, after, ChunkSize, ct) is { Count: > 0 } rowNos)
        {
            await dispatcher.SendInChunksAsync(rowNos, ChunkSize, chunk => new ImportMarketplaceChunkCommand(command.ImportId, chunk), ct);
            after = rowNos[^1];
        }

        return (await imports.ReportAsync(command.ImportId, ct))!;
    }
}

public sealed record ImportMarketplaceChunkCommand(Guid ImportId, IReadOnlyList<int> RowNos) : ICommand<Result<int>>;

/// <summary>
/// One chunk = one transaction = the orders AND the status of their rows. Every order is made by the DOMAIN: creating
/// 100 aggregates in memory costs microseconds — what was slow was asking the database for each of them.
/// </summary>
public sealed class ImportMarketplaceChunkHandler(IMarketplaceImports imports, IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<ImportMarketplaceChunkCommand, Result<int>>
{
    public async Task<Result<int>> HandleAsync(ImportMarketplaceChunkCommand command, CancellationToken ct = default)
    {
        var header = await imports.FindAsync(command.ImportId, ct);
        if (header is null) return MarketplaceImportErrors.NotFound;

        var rows = await imports.PendingAsync(command.ImportId, command.RowNos, ct);
        var references = rows.Where(r => MarketplaceReference.IsValid(header.Marketplace, r.Order.OrderNo))
            .ToDictionary(r => r.RowNo, r => new MarketplaceReference(header.Marketplace, r.Order.OrderNo));

        // One question for the whole chunk. The unique index on the reference still has the last word: if another import
        // stores the same order between this query and our commit, the save fails as a conflict and the chunk is retried.
        var known = new HashSet<MarketplaceReference>(await orders.AlreadyImportedAsync([.. references.Values.Distinct()], ct));

        List<ImportRowOutcome> outcomes = [];
        foreach (var row in rows)
        {
            if (!references.TryGetValue(row.RowNo, out var reference))
            {
                outcomes.Add(Rejected(row, "marketplace.invalid_order_no"));
                continue;
            }
            if (!known.Add(reference))   // in the database, or earlier in this same file
            {
                outcomes.Add(new(row.RowNo, ImportRowStatus.Duplicate));
                continue;
            }

            var order = ToOrder(row.Order, reference, header);
            if (order.IsFailure)
            {
                outcomes.Add(Rejected(row, order.Error.Code));
                known.Remove(reference);   // a corrected line further down may still come in
                continue;
            }
            await orders.AddAsync(order.Value, ct);
            outcomes.Add(new(row.RowNo, ImportRowStatus.Imported));
        }

        await imports.RecordAsync(command.ImportId, outcomes, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return outcomes.Count(o => o.Status == ImportRowStatus.Imported);
    }

    private static ImportRowOutcome Rejected(PendingMarketplaceRow row, string problem) => new(row.RowNo, ImportRowStatus.Rejected, problem);

    /// <summary>From the marketplace's words to ours. A malformed row is an expected refusal here, not an exception.</summary>
    private Result<Order> ToOrder(MarketplaceOrderRow row, MarketplaceReference reference, MarketplaceImportHeader header)
    {
        if (!Email.IsValid(row.BuyerEmail)) return Error.Validation("marketplace.invalid_email", "The buyer's e-mail is not valid.");
        if (row.Lines is null || row.Lines.Any(l => !Sku.IsValid(l.Sku) || !Quantity.IsValid(l.Quantity) || l.UnitPrice < 0))
            return Error.Validation("marketplace.invalid_line", "A line has an invalid SKU, quantity or price.");

        return Order.ImportFromMarketplace(reference, header.Account, new Email(row.BuyerEmail),
            row.Lines.Select(l => new OrderLine(new Sku(l.Sku), new Quantity(l.Quantity), Money.Vnd(l.UnitPrice))), clock.GetUtcNow());
    }
}

public sealed class ProcessMarketplaceImportCommandValidator : AbstractValidator<ProcessMarketplaceImportCommand>
{
    public ProcessMarketplaceImportCommandValidator() => RuleFor(c => c.ImportId).NotEmpty();
}

public sealed class ImportMarketplaceChunkCommandValidator : AbstractValidator<ImportMarketplaceChunkCommand>
{
    public ImportMarketplaceChunkCommandValidator()
    {
        RuleFor(c => c.ImportId).NotEmpty();
        RuleFor(c => c.RowNos.Count).InclusiveBetween(1, ProcessMarketplaceImportHandler.ChunkSize);
    }
}
