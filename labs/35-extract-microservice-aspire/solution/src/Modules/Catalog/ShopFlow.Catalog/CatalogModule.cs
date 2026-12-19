using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Catalog.Contracts;

namespace ShopFlow.Catalog;

/// <summary>
/// Lab 27: the Catalog's own data. In ShopFlow the product catalogue is fed by the PIM team; this module only serves
/// prices to the rest of the monolith. Its storage is its own business (in memory today, a "catalog" schema or a
/// search index tomorrow) — no other module may read it directly.
/// </summary>
public sealed class CatalogStore
{
    private readonly Dictionary<string, (decimal Amount, string Currency)> _prices = new(StringComparer.OrdinalIgnoreCase)
    {
        ["IP16-128"] = (25_000_000m, "VND"),
        ["IP16-PRO-1TB"] = (45_000_000m, "VND"),   // Lab 27: the flash-sale item with very little stock
        ["APP-PRO2"] = (5_000_000m, "VND"),
        ["CASE-01"] = (150_000m, "VND"),
    };

    private readonly Lock _gate = new();

    public void SetPrice(string sku, decimal amount, string currency = "VND")
    {
        lock (_gate) _prices[sku] = (amount, currency);
    }

    public void Discontinue(string sku)
    {
        lock (_gate) _prices.Remove(sku);
    }

    internal IReadOnlyList<CatalogPrice> Find(IEnumerable<string> skus)
    {
        lock (_gate)
            return skus.Where(_prices.ContainsKey)
                .Select(sku => new CatalogPrice(sku, _prices[sku].Amount, _prices[sku].Currency))
                .ToList();
    }
}

/// <summary>The module's facade: the implementation of its public contract. Internal — callers only see ICatalogModule.</summary>
internal sealed class CatalogModule(CatalogStore store) : ICatalogModule
{
    public Task<IReadOnlyList<CatalogPrice>> GetCurrentPricesAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default) =>
        Task.FromResult(store.Find(skus));
}

public static class CatalogModuleRegistration
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddSingleton<CatalogStore>();
        services.AddSingleton<ICatalogModule, CatalogModule>();
        return services;
    }
}
