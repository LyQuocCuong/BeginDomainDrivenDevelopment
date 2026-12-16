using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

/// <summary>Goods arrived at the warehouse. A SKU seen for the first time starts being tracked.</summary>
public sealed record ReceiveStockCommand(string Sku, int Quantity) : ICommand<Result>;

public sealed class ReceiveStockHandler(IStockItemRepository stock, IInventoryUnitOfWork unitOfWork)
    : ICommandHandler<ReceiveStockCommand, Result>
{
    public async Task<Result> HandleAsync(ReceiveStockCommand command, CancellationToken ct = default)
    {
        var sku = new Sku(command.Sku);
        var item = await stock.FindAsync(sku, ct);
        if (item is null)
        {
            item = StockItem.Track(sku);
            await stock.AddAsync(item, ct);
        }

        item.Receive(new Quantity(command.Quantity));
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class ReceiveStockCommandValidator : AbstractValidator<ReceiveStockCommand>
{
    public ReceiveStockCommandValidator()
    {
        RuleFor(c => c.Sku).Must(Sku.IsValid).WithMessage("Not a valid SKU.");
        RuleFor(c => c.Quantity).Must(Quantity.IsValid).WithMessage($"Quantity must be between 1 and {Quantity.Max}.");
    }
}
