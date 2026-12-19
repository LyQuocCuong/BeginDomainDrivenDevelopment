using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.BuildingBlocks.Web;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Inventory.Api;

/// <summary>
/// Lab 27: the Inventory module's HTTP endpoints — the warehouse team's API. Same rules: dispatch, translate.
/// Lab 35: they moved out of the Bootstrapper into the module, so that ANY host can serve them — the monolith
/// (Inventory in process) or the Inventory service (Inventory on its own).
/// </summary>
public static class InventoryEndpoints
{
    public static RouteGroupBuilder MapInventoryEndpoints(this IEndpointRouteBuilder api)
    {
        var inventory = api.MapGroup("/inventory").WithTags("Inventory");
        inventory.MapGet("/{sku}", GetStockLevel);
        inventory.MapPost("/{sku}/receipts", ReceiveStock);
        inventory.MapPost("/{sku}/adjustments", AdjustStock);   // Lab 32: corrections are new events
        inventory.MapGet("/{sku}/history", GetStockHistory);    // Lab 32: "why is the stock 7?"
        inventory.MapGet("/dashboard", GetDashboard);             // Lab 33: projections, maybe a moment behind
        inventory.MapPost("/projections/stock-activity/rebuild", RebuildStockActivity);
        // TODO Lab 35 (1): serve IInventoryModule OVER HTTP — map POST "/availability" to CheckAvailability below
        //   (route InventoryRoutes.Availability, body AvailabilityRequest → AvailabilityReply).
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
        if (adjusted.IsFailure) return adjusted.Error.ToProblem();

        // Lab 33: the adjustment IS recorded (the event and the inline stock level are committed). The dashboard's
        // activity is not, yet: 202 Accepted + where to look, and the position to wait for.
        var position = (await dispatcher.QueryAsync(new GetProjectionProgressQuery(), ct)).LatestPosition;
        return TypedResults.Accepted($"/api/v1/inventory/dashboard?position={position}", new AcceptedWrite(position));
    }

    /// <summary>
    /// Lab 33: <c>?position=N</c> = "I wrote something at N, show me a dashboard that includes it". Until the async
    /// projection has reached N: 202 + Retry-After (the screen shows "updating…") — a READ-YOUR-WRITES check, by polling.
    /// </summary>
    private static async Task<IResult> GetDashboard(bool? lowStock, long? position, IDispatcher dispatcher, HttpResponse response, CancellationToken ct)
    {
        var dashboard = await dispatcher.QueryAsync(new GetInventoryDashboardQuery(lowStock ?? false), ct);
        var progress = dashboard.Progress;
        if (position is { } wanted && !progress.HasReached(wanted))
        {
            response.Headers.RetryAfter = "1";
            return TypedResults.Json(new { status = "processing", position = wanted, progress.ProjectedPosition },
                statusCode: StatusCodes.Status202Accepted);
        }

        return TypedResults.Ok(new
        {
            status = progress.Behind == 0 ? "upToDate" : "updating",
            progress.ProjectedPosition,
            progress.LatestPosition,
            progress.Behind,
            dashboard.Rows,
        });
    }

    /// <summary>Lab 35: the module's synchronous contract, served as is — see <see cref="InventoryRoutes"/>.</summary>
    private static async Task<IResult> CheckAvailability(AvailabilityRequest body, IInventoryModule inventory, CancellationToken ct) =>
        TypedResults.Ok(new AvailabilityReply(await inventory.FindShortagesAsync(body.Items ?? [], ct)));

    private static async Task<IResult> RebuildStockActivity(IDispatcher dispatcher, CancellationToken ct) =>
        TypedResults.Ok(await dispatcher.SendAsync(new RebuildStockActivityCommand(), ct));

    private static async Task<IResult> GetStockHistory(string sku, IDispatcher dispatcher, CancellationToken ct) =>
        await dispatcher.QueryAsync(new GetStockHistoryQuery(sku.Trim().ToUpperInvariant()), ct) is { } history
            ? TypedResults.Ok(history)
            : Error.NotFound("inventory.unknown_sku", $"Inventory does not track SKU '{sku}'.").ToProblem();
}

public sealed record ReceiveStockRequest(int Quantity);

/// <summary>Lab 32: <c>{ "delta": -3, "reason": "Damaged" }</c> — the reason as text (Stocktake, Damaged, Lost, Found, ReceiptCorrection).</summary>
public sealed record AdjustStockRequest(int Delta, string Reason);

/// <summary>Lab 33: a write that was recorded, and the event position its read models must reach to show it.</summary>
public sealed record AcceptedWrite(long Position);
