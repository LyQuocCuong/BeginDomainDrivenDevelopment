using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Infrastructure.Catalog;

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
#pragma warning disable CS9113 // options and time are for the TODO
public sealed class CachedCatalogPrices(ICatalogPrices inner, CatalogCacheOptions options, TimeProvider time) : ICatalogPrices
{
    // TODO Lab 25: keep each price found for options.TimeToLive (read the time from `time`), ask `inner` only for the SKUs
    //  not cached (in ONE call), and never cache a SKU the catalog does not sell. Tests: CachedCatalogPricesTests.
    public Task<PriceList> GetCurrentPricesAsync(IEnumerable<Sku> skus, CancellationToken ct = default) =>
        inner.GetCurrentPricesAsync(skus, ct);
}
