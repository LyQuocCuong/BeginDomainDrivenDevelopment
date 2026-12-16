using System.Collections.Concurrent;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Catalog;

/// <summary>How long a price read from the catalog may be reused. Agreed with Pricing: a change shows within a minute.</summary>
public sealed record CatalogCacheOptions(TimeSpan TimeToLive)
{
    public static CatalogCacheOptions Default { get; } = new(TimeSpan.FromSeconds(60));
}

/// <summary>
/// Lab 25 — DECORATOR (cache-aside) around the Catalog port: same interface, the checkout handler does not change.
/// Safe here because prices are REFERENCE data read by many and written elsewhere; the order keeps the price it was
/// placed at, so a price at most one minute old is a business decision, not a bug.
/// Never put a cache like this in front of the repository of an aggregate you are about to CHANGE (Break &amp; Fix).
/// Only prices found are cached: a newly listed product is sellable at once.
/// </summary>
public sealed class CachedCatalogPrices(ICatalogPrices inner, CatalogCacheOptions options, TimeProvider time) : ICatalogPrices
{
    private sealed record Entry(Money Price, DateTimeOffset ExpiresAt);

    private readonly ConcurrentDictionary<Sku, Entry> _entries = new();

    public async Task<PriceList> GetCurrentPricesAsync(IEnumerable<Sku> skus, CancellationToken ct = default)
    {
        var now = time.GetUtcNow();
        var prices = new Dictionary<Sku, Money>();
        var missing = new List<Sku>();
        foreach (var sku in skus.Distinct())
        {
            if (_entries.TryGetValue(sku, out var entry) && entry.ExpiresAt > now)
                prices[sku] = entry.Price;
            else
                missing.Add(sku);
        }

        if (missing.Count > 0)   // one call for everything not cached, never one call per SKU
        {
            var loaded = await inner.GetCurrentPricesAsync(missing, ct);
            foreach (var sku in missing)
            {
                var price = loaded.PriceOf(sku);
                if (price.IsFailure) continue;   // not sold: not cached, the handler reports it as usual
                prices[sku] = price.Value;
                _entries[sku] = new Entry(price.Value, now + options.TimeToLive);
            }
        }

        return new PriceList(prices);
    }
}
