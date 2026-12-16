using ShopFlow.Bootstrapper.Errors;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;

namespace ShopFlow.Bootstrapper.Endpoints;

/// <summary>Lab 27: the Inventory module's HTTP endpoints — the warehouse team's API. Same rules: dispatch, translate.</summary>
public static class InventoryEndpoints
{
    public static RouteGroupBuilder MapInventoryEndpoints(this IEndpointRouteBuilder api)
    {
        var inventory = api.MapGroup("/inventory").WithTags("Inventory");
        inventory.MapGet("/{sku}", GetStockLevel);
        inventory.MapPost("/{sku}/receipts", ReceiveStock);
        return inventory;
    }

    private static async Task<IResult> GetStockLevel(string sku, IDispatcher dispatcher, CancellationToken ct)
    {
        var levels = await dispatcher.QueryAsync(new GetStockLevelsQuery([sku.Trim().ToUpperInvariant()]), ct);
        return levels.SingleOrDefault() is { } level
            ? TypedResults.Ok(level)
            : Error.NotFound("inventory.unknown_sku", $"Inventory does not track SKU '{sku}'.").ToProblem();
    }

    private static async Task<IResult> ReceiveStock(string sku, ReceiveStockRequest body, IDispatcher dispatcher, CancellationToken ct)
    {
        var received = await dispatcher.SendAsync(new ReceiveStockCommand(sku, body.Quantity), ct);
        return received.IsSuccess ? TypedResults.NoContent() : received.Error.ToProblem();
    }
}

public sealed record ReceiveStockRequest(int Quantity);
