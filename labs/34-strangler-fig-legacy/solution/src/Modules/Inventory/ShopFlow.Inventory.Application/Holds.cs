using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

// Lab 34 — synchronous holds, for a caller that must answer AT ONCE and has no payment step to wait for: the strangler
// facade in front of the legacy order API (an old order is "placed" the moment the legacy app saves it). Same domain
// decisions as the messaging handlers (Lab 31): every line or none, never more than is available — only the hold has
// no expiry (holdUntil: null), and the answer is a Result instead of a reply message.

/// <summary>Hold these units for <paramref name="OrderId"/>, without expiry. Holding again for the same order changes nothing.</summary>
public sealed record HoldStockCommand(Guid OrderId, IReadOnlyList<StockLine> Lines) : ICommand<Result>;

public sealed class HoldStockHandler(IStockItemRepository stock, IInventoryUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<HoldStockCommand, Result>
{
    public async Task<Result> HandleAsync(HoldStockCommand command, CancellationToken ct = default)
    {
        var items = await StockLines.LoadAsync(stock, command.Lines, ct);
        StockLines.ReleaseExpired(items.Values, clock.GetUtcNow());

        if (StockLines.FirstProblem(items, command.OrderId, command.Lines) is { } problem)
            return InventoryErrors.CannotHold(problem);

        foreach (var line in command.Lines)
            items[new Sku(line.Sku)].Reserve(command.OrderId, new Quantity(line.Quantity), holdUntil: null);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>Give back what <paramref name="OrderId"/> holds. Answers how many units that was (0: it held nothing).</summary>
public sealed record ReleaseHoldCommand(Guid OrderId, IReadOnlyList<string> Skus, string Reason) : ICommand<Result<int>>;

public sealed class ReleaseHoldHandler(IStockItemRepository stock, IInventoryUnitOfWork unitOfWork)
    : ICommandHandler<ReleaseHoldCommand, Result<int>>
{
    public async Task<Result<int>> HandleAsync(ReleaseHoldCommand command, CancellationToken ct = default)
    {
        var items = await stock.FindManyAsync(command.Skus.Where(Sku.IsValid).Select(s => new Sku(s)).Distinct().ToList(), ct);
        var released = 0;
        foreach (var item in items)
        {
            released += item.Reservations.Where(r => r.OrderId == command.OrderId).Sum(r => r.Quantity);
            item.Release(command.OrderId, command.Reason);
        }
        await unitOfWork.SaveChangesAsync(ct);
        return released;
    }
}
