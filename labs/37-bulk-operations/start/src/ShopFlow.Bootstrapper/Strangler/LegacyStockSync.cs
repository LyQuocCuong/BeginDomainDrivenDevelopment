using System.Text.Json.Nodes;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Bootstrapper.Strangler;

/// <summary>
/// Lab 34 — TEMPORARY DATA SYNC between the two stores of the same fact (the legacy Products.Stock column and the
/// Inventory streams):
/// <list type="bullet">
///   <item><b>initial load</b> at the cutover: Inventory is brought to what the legacy app says is in stock
///   (a receipt for a SKU it does not track yet, a stocktake adjustment for one it does);</item>
///   <item><b>reconciliation</b> afterwards (<c>dryRun</c>): the legacy app still updates its own column on every
///   order and cancel the facade forwards, so the two numbers must stay equal. A difference = a path that bypasses the
///   facade (a SQL script, a forgotten endpoint, a legacy bug) — found BEFORE the legacy column is switched off.</item>
/// </list>
/// Throw-away code: it dies with the legacy app, like the scaffolding around a building.
/// </summary>
public sealed class LegacyStockSync(LegacyApi legacy, IInventoryModule inventory, IDispatcher dispatcher)
{
    public async Task<IReadOnlyList<StockDrift>> RunAsync(bool dryRun, CancellationToken ct)
    {
        var report = new List<StockDrift>();
        foreach (var product in (await legacy.GetProductsAsync(ct)).OfType<JsonObject>())
        {
            var sku = (string)product["sku"]!;
            var legacyStock = Math.Max(0, (int)product["stock"]!);   // an oversold legacy product (-2) has 0, not -2
            var level = await inventory.GetStockLevelAsync(sku, ct);
            var before = level?.Available ?? 0;

            var action = (level, legacyStock - before) switch
            {
                (_, 0) => "in sync",
                (null, var missing) => $"receive {missing}",
                (_, var delta) => $"adjust {delta:+#;-#}",
            };
            if (!dryRun && action != "in sync")
                await ApplyAsync(sku, level is null, legacyStock - before, ct);

            var after = dryRun ? before : (await inventory.GetStockLevelAsync(sku, ct))?.Available ?? 0;
            report.Add(new StockDrift(sku, legacyStock, before, after, action));
        }
        return report;
    }

    private async Task ApplyAsync(string sku, bool untracked, int delta, CancellationToken ct)
    {
        // Inventory accepts at most 999 units per receipt or adjustment (Lab 32): bigger gaps go in several steps.
        while (delta != 0)
        {
            var step = Math.Clamp(delta, -999, 999);
            var done = untracked
                ? await dispatcher.SendAsync(new ReceiveStockCommand(sku, step), ct)
                : await dispatcher.SendAsync(new AdjustStockCommand(sku, step, AdjustmentReason.Stocktake), ct);
            if (done.IsFailure) throw new InvalidOperationException($"Cannot sync {sku}: {done.Error.Message}");
            untracked = false;
            delta -= step;
        }
    }
}

/// <param name="Action">"in sync", "receive N" or "adjust ±N" — what the sync does (or would do, in a dry run).</param>
public sealed record StockDrift(string Sku, int LegacyStock, int AvailableBefore, int AvailableAfter, string Action);
