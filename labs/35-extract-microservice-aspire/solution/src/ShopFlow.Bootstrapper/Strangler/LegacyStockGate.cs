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
        var products = await legacy.GetProductsAsync(ct);
        foreach (var product in products.OfType<JsonObject>())
        {
            var level = await inventory.GetStockLevelAsync((string)product["sku"]!, ct);
            product["stock"] = level?.Available ?? 0;   // a SKU Inventory does not track is not for sale
        }
        return Results.Json(products);
    }

    /// <summary>POST /api/orders — the web shop's door.</summary>
    public async Task<IResult> PlaceOrderAsync(JsonObject? body, CancellationToken ct)
    {
        var skus = await legacy.GetSkusByProductIdAsync(ct);
        // Anything the facade does not understand (no items, an unknown product…) goes to the legacy app untouched:
        // its answer (400, 500…) stays the answer — the facade changes ONE behaviour, not the error handling.
        if (Lines(body?["items"], skus, "productId", "quantity") is not { Count: > 0 } lines)
            return (await legacy.PostAsync("/api/orders", body, ct)).ToResult();

        if (await ShortagesAsync(lines, ct) is { } refused) return refused;

        var created = await legacy.PostAsync("/api/orders", body, ct);
        if (!created.IsSuccess) return created.ToResult();

        var orderId = (int)created.Json()!["id"]!;
        return await HoldOrCompensateAsync(orderId, lines, ct) ?? created.ToResult();
    }

    /// <summary>
    /// POST /api/import/marketplace-orders — the marketplace's door (the copy-paste that oversold in Lab 00). Each
    /// marketplace order is checked and forwarded ON ITS OWN, so each created legacy id belongs to one known order.
    /// </summary>
    public async Task<IResult> ImportMarketplaceOrdersAsync(JsonArray? orders, HttpResponse response, CancellationToken ct)
    {
        var skus = (await legacy.GetSkusByProductIdAsync(ct)).Values.ToHashSet(StringComparer.Ordinal);
        var createdIds = new JsonArray();
        var refused = new List<string>();

        foreach (var order in (orders ?? []).OfType<JsonObject>())
        {
            var sku = (string?)order["sku"];
            var qty = (int?)order["qty"] ?? 0;
            var lines = sku is not null && skus.Contains(sku) && qty > 0 ? [new StockLine(sku, qty)] : new List<StockLine>();

            // Unknown SKU: the legacy app skips it silently — a behaviour old clients rely on. Keep it.
            if (lines.Count > 0 && (await inventory.FindShortagesAsync([new RequestedItem(sku!, qty)], ct)).Count > 0)
            {
                refused.Add((string?)order["externalId"] ?? "?");
                continue;
            }

            var created = await legacy.PostAsync("/api/import/marketplace-orders", new JsonArray(order.DeepClone()), ct);
            if (!created.IsSuccess) return created.ToResult();
            foreach (var id in created.Json()!.AsArray().Select(n => (int)n!))
            {
                if (lines.Count > 0 && await HoldOrCompensateAsync(id, lines, ct) is not null)
                    refused.Add((string?)order["externalId"] ?? "?");
                else
                    createdIds.Add(id);
            }
        }

        // The legacy answer was a list of ids: still is. Which marketplace orders were refused travels in a header
        // (old clients ignore it; the new connector reads it).
        if (refused.Count > 0) response.Headers["X-Stock-Refused"] = string.Join(",", refused);
        return Results.Json(createdIds);
    }

    /// <summary>POST /api/orders/{id}/cancel — the legacy app cancels; Inventory gives the units back, once.</summary>
    public async Task<IResult> CancelOrderAsync(int id, CancellationToken ct)
    {
        var before = await legacy.GetOrderAsync(id, ct);
        var cancelled = await legacy.PostAsync($"/api/orders/{id}/cancel", null, ct);
        if (!cancelled.IsSuccess || !before.IsSuccess) return cancelled.ToResult();

        // The legacy app cancels the same order twice and puts its stock back twice (one more Lab 00 bug). The
        // facade gives units back only for an order that was not cancelled yet.
        if ((string?)before.Json()!["status"] == "Canceled") return cancelled.ToResult();

        var lines = Lines(before.Json()!["items"], await legacy.GetSkusByProductIdAsync(ct), "productId", "quantity");
        var released = await dispatcher.SendAsync(
            new ReleaseHoldCommand(LegacyIds.Order(id), lines.Select(l => l.Sku).ToList(), "legacy order cancelled"), ct);

        // TEMPORARY DATA SYNC: an order placed BEFORE the cutover holds nothing in Inventory — its units were already
        // counted out by the initial load (LegacyStockSync). Cancelling it brings them back as a receipt.
        if (released.IsSuccess && released.Value == 0)
            foreach (var line in lines)
                await dispatcher.SendAsync(new ReceiveStockCommand(line.Sku, line.Quantity), ct);

        return cancelled.ToResult();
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
