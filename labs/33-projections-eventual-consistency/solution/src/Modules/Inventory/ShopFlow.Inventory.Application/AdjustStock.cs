using FluentValidation;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

/// <summary>
/// Lab 32: the counted stock differs from the books (a stocktake, broken units, a receipt keyed wrong). The books are
/// corrected by a NEW event, StockAdjusted; nothing already recorded is ever changed.
/// </summary>
public sealed record AdjustStockCommand(string Sku, int Delta, AdjustmentReason Reason) : ICommand<Result>;

public sealed class AdjustStockHandler(IStockItemRepository stock, IInventoryUnitOfWork unitOfWork)
    : ICommandHandler<AdjustStockCommand, Result>
{
    public async Task<Result> HandleAsync(AdjustStockCommand command, CancellationToken ct = default)
    {
        if (await stock.FindAsync(new Sku(command.Sku), ct) is not { } item)
            return InventoryErrors.UnknownSku(command.Sku);

        var adjusted = item.Adjust(command.Delta, command.Reason);
        if (adjusted.IsFailure) return adjusted;

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class AdjustStockCommandValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockCommandValidator()
    {
        RuleFor(c => c.Sku).Must(Sku.IsValid).WithMessage("Not a valid SKU.");
        RuleFor(c => c.Delta).NotEqual(0).InclusiveBetween(-Quantity.Max, Quantity.Max)
            .WithMessage($"An adjustment adds or removes between 1 and {Quantity.Max} units.");
        // A new adjustment must say WHY: "Unspecified" only exists for the events recorded before reasons did.
        RuleFor(c => c.Reason).IsInEnum().NotEqual(AdjustmentReason.Unspecified).WithMessage("Say why the stock is adjusted.");
    }
}
