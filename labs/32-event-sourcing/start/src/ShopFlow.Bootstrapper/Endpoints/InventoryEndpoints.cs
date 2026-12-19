using ShopFlow.Bootstrapper.Errors;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Bootstrapper.Endpoints;

/// <summary>Lab 27: the Inventory module's HTTP endpoints — the warehouse team's API. Same rules: dispatch, translate.</summary>
public static class InventoryEndpoints
{
    public static RouteGroupBuilder MapInventoryEndpoints(this IEndpointRouteBuilder api)
    {
        var inventory = api.MapGroup("/inventory").WithTags("Inventory");
        inventory.MapGet("/{sku}", GetStockLevel);
        inventory.MapPost("/{sku}/receipts", ReceiveStock);
        inventory.MapPost("/{sku}/adjustments", AdjustStock);   // Lab 32: corrections are new events
        inventory.MapGet("/{sku}/history", GetStockHistory);    // Lab 32: "why is the stock 7?"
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

    private static async Task<IResult> AdjustStock(string sku, AdjustStockRequest body, IDispatcher dispatcher, CancellationToken ct)
    {
        if (!Enum.TryParse<AdjustmentReason>(body.Reason, ignoreCase: true, out var reason) || int.TryParse(body.Reason, out _))
            return Error.Validation("inventory.unknown_reason", $"'{body.Reason}' is not a reason for an adjustment.").ToProblem();

        var adjusted = await dispatcher.SendAsync(new AdjustStockCommand(sku, body.Delta, reason), ct);
        return adjusted.IsSuccess ? TypedResults.NoContent() : adjusted.Error.ToProblem();
    }

    private static async Task<IResult> GetStockHistory(string sku, IDispatcher dispatcher, CancellationToken ct) =>
        await dispatcher.QueryAsync(new GetStockHistoryQuery(sku.Trim().ToUpperInvariant()), ct) is { } history
            ? TypedResults.Ok(history)
            : Error.NotFound("inventory.unknown_sku", $"Inventory does not track SKU '{sku}'.").ToProblem();
}

public sealed record ReceiveStockRequest(int Quantity);

/// <summary>Lab 32: <c>{ "delta": -3, "reason": "Damaged" }</c> — the reason as text (Stocktake, Damaged, Lost, Found, ReceiptCorrection).</summary>
public sealed record AdjustStockRequest(int Delta, string Reason);
