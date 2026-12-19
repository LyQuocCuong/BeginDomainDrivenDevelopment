using System.Text.Json.Nodes;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;

namespace ShopFlow.Bootstrapper.Strangler;

/// <summary>
/// Lab 34 — the ANTI-CORRUPTION LAYER between the legacy order API and the new Inventory module, for the STOCK
/// capability only. It speaks legacy on one side (int product ids, int order ids, the legacy JSON) and Inventory on the
/// other (SKUs, Guid order ids, holds). The legacy app keeps owning the orders; Inventory now owns the stock:
/// <list type="bullet">
///   <item>products: the legacy list, with "stock" REPLACED by what Inventory says is available;</item>
///   <item>the two doors that take stock (web orders, marketplace import): Inventory must agree BEFORE the legacy app
///   saves the order — one rule for both doors, which is exactly what SF-1001 needed;</item>
///   <item>cancel: the legacy app cancels, Inventory gives the units back.</item>
/// </list>
/// </summary>
public sealed class LegacyStockGate(LegacyApi legacy, IInventoryModule inventory, IDispatcher dispatcher, ILogger<LegacyStockGate> logger)
{
    /// <summary>GET /api/products — RESPONSE COMPOSITION: every legacy field passes through, Inventory owns "stock".</summary>
    public async Task<IResult> ListProductsAsync(CancellationToken ct)
    {
        // TODO Lab 34 (1): RESPONSE COMPOSITION — keep every legacy field, but "stock" belongs to Inventory now:
        //   for each product, product["stock"] = (await inventory.GetStockLevelAsync(sku))?.Available ?? 0.
        var products = await legacy.GetProductsAsync(ct);
        return Results.Json(products);
    }

    /// <summary>POST /api/orders — the web shop's door.</summary>
    public async Task<IResult> PlaceOrderAsync(JsonObject? body, CancellationToken ct)
    {
        // TODO Lab 34 (2): the web door. Map the lines (Lines(body?["items"], skus, "productId", "quantity")); nothing to
        //   map → forward untouched. ShortagesAsync → 409 BEFORE the legacy app sees the order. Then forward, read the new
        //   legacy id, and HoldOrCompensateAsync(id, lines) — null = held, else its 409 (the order was cancelled again).
        return (await legacy.PostAsync("/api/orders", body, ct)).ToResult();
    }

    /// <summary>
    /// POST /api/import/marketplace-orders — the marketplace's door (the copy-paste that oversold in Lab 00). Each
    /// marketplace order is checked and forwarded ON ITS OWN, so each created legacy id belongs to one known order.
    /// </summary>
    public async Task<IResult> ImportMarketplaceOrdersAsync(JsonArray? orders, HttpResponse response, CancellationToken ct)
    {
        // TODO Lab 34 (3): the marketplace door — SAME rule as the web door. Forward each marketplace order ON ITS OWN
        //   (new JsonArray(order.DeepClone())): unknown SKU → forward (the legacy app skips it, keep that); shortage →
        //   skip it and remember its externalId; else forward, then HoldOrCompensateAsync for the created id.
        //   Answer the list of created ids; refused externalIds go in the "X-Stock-Refused" header.
        _ = response;
        return (await legacy.PostAsync("/api/import/marketplace-orders", orders, ct)).ToResult();
    }

    /// <summary>POST /api/orders/{id}/cancel — the legacy app cancels; Inventory gives the units back, once.</summary>
    public async Task<IResult> CancelOrderAsync(int id, CancellationToken ct)
    {
        // TODO Lab 34 (4): TEMPORARY DATA SYNC of a cancel. Read the order first (legacy.GetOrderAsync), forward the cancel;
        //   if it worked and the order was not "Canceled" already: ReleaseHoldCommand(LegacyIds.Order(id), skus, …);
        //   0 units released = an order from before the cutover → ReceiveStockCommand for each line.
        return (await legacy.PostAsync($"/api/orders/{id}/cancel", null, ct)).ToResult();
    }

    private async Task<IResult?> ShortagesAsync(IReadOnlyList<StockLine> lines, CancellationToken ct)
    {
        var shortages = await inventory.FindShortagesAsync(lines.Select(l => new RequestedItem(l.Sku, l.Quantity)).ToList(), ct);
        return shortages.Count == 0
            ? null
            : OutOfStock(string.Join(" ", shortages.Select(s => $"{s.Sku}: {s.Requested} requested, {s.Available} available.")));
    }

    /// <summary>
    /// Holds the units for the order the legacy app just saved. The check before was not a lock: another request may
    /// have taken the last unit in between. Then the legacy order is CANCELLED again (a compensation) and the client
    /// gets the same 409 as if the check had caught it. Null = held.
    /// </summary>
    private async Task<IResult?> HoldOrCompensateAsync(int legacyOrderId, IReadOnlyList<StockLine> lines, CancellationToken ct)
    {
        var held = await dispatcher.SendAsync(new HoldStockCommand(LegacyIds.Order(legacyOrderId), lines), ct);
        if (held.IsSuccess) return null;

        logger.LogWarning("Legacy order {OrderId} lost the race for stock ({Problem}); cancelling it", legacyOrderId, held.Error.Message);
        await legacy.PostAsync($"/api/orders/{legacyOrderId}/cancel", null, ct);
        return OutOfStock(held.Error.Message);
    }

    private static IResult OutOfStock(string detail) =>
        Results.Problem(detail, statusCode: StatusCodes.Status409Conflict, title: "Not enough stock",
            extensions: new Dictionary<string, object?> { ["code"] = "legacy.out_of_stock" });

    /// <summary>legacy lines (product id + quantity) → Inventory lines (SKU + quantity); anything unknown → empty.</summary>
    private static List<StockLine> Lines(JsonNode? items, IReadOnlyDictionary<int, string> skus, string idField, string qtyField)
    {
        if (items is not JsonArray array) return [];
        var lines = new List<StockLine>();
        foreach (var item in array.OfType<JsonObject>())
        {
            if ((int?)item[idField] is not { } productId || !skus.TryGetValue(productId, out var sku)) return [];
            if ((int?)item[qtyField] is not { } quantity || quantity <= 0) return [];
            lines.Add(new StockLine(sku, quantity));
        }
        return lines;
    }
}

/// <summary>
/// Lab 34: legacy ids ↔ new ids. A legacy order id becomes the Guid of its hold in Inventory, DETERMINISTICALLY — no
/// mapping table to keep in sync, and the same legacy order always finds the same hold (retries, cancel).
/// </summary>
public static class LegacyIds
{
    public static Guid Order(int legacyOrderId) => Guid.Parse($"1e9ac000-0000-4000-8000-{legacyOrderId:D12}");
}
