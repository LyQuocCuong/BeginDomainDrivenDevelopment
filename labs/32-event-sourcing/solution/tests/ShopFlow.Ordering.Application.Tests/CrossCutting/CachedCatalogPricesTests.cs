using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Catalog;

namespace ShopFlow.Ordering.Application.Tests.CrossCutting;

/// <summary>Lab 25: a cache-aside DECORATOR in front of the Catalog port — reference data, read often, written elsewhere.</summary>
public class CachedCatalogPricesTests
{
    private static readonly Sku AirPods = new("APP-PRO2");
    private static readonly Sku Case = new("CASE-01");

    private readonly InMemoryCatalogPrices _catalog = new();
    private readonly CountingCatalog _counting;
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));
    private readonly CachedCatalogPrices _cached;

    public CachedCatalogPricesTests()
    {
        _counting = new CountingCatalog(_catalog);
        _cached = new CachedCatalogPrices(_counting, new CatalogCacheOptions(TimeSpan.FromSeconds(60)), _clock);
    }

    [Fact]
    public async Task A_price_read_a_moment_ago_is_served_from_the_cache()
    {
        await _cached.GetCurrentPricesAsync([AirPods], TestContext.Current.CancellationToken);
        _clock.Advance(TimeSpan.FromSeconds(30));
        var prices = await _cached.GetCurrentPricesAsync([AirPods], TestContext.Current.CancellationToken);

        prices.PriceOf(AirPods).Value.ShouldBe(Money.Vnd(5_000_000m));
        _counting.Requests.Count.ShouldBe(1);   // the catalog was asked once
    }

    [Fact]
    public async Task A_price_change_shows_once_the_cached_price_expires()   // the minute agreed with Pricing
    {
        await _cached.GetCurrentPricesAsync([AirPods], TestContext.Current.CancellationToken);
        _catalog.SetPrice(AirPods, Money.Vnd(4_800_000m));

        _clock.Advance(TimeSpan.FromSeconds(59));
        (await _cached.GetCurrentPricesAsync([AirPods], TestContext.Current.CancellationToken)).PriceOf(AirPods).Value
            .ShouldBe(Money.Vnd(5_000_000m));   // still the old price — by design, at most a minute
        _clock.Advance(TimeSpan.FromSeconds(1));
        (await _cached.GetCurrentPricesAsync([AirPods], TestContext.Current.CancellationToken)).PriceOf(AirPods).Value
            .ShouldBe(Money.Vnd(4_800_000m));
    }

    [Fact]
    public async Task Only_the_skus_not_cached_are_asked_for_in_one_call()
    {
        await _cached.GetCurrentPricesAsync([AirPods], TestContext.Current.CancellationToken);
        var prices = await _cached.GetCurrentPricesAsync([AirPods, Case], TestContext.Current.CancellationToken);

        prices.PriceOf(Case).Value.ShouldBe(Money.Vnd(150_000m));
        _counting.Requests.Count.ShouldBe(2);
        _counting.Requests[1].ShouldBe([Case]);
    }

    [Fact]
    public async Task A_product_not_sold_is_not_cached_so_a_new_listing_sells_at_once()
    {
        var watch = new Sku("WATCH-9");
        (await _cached.GetCurrentPricesAsync([watch], TestContext.Current.CancellationToken)).PriceOf(watch)
            .ShouldFailWith("product.not_sold");

        _catalog.SetPrice(watch, Money.Vnd(9_000_000m));

        (await _cached.GetCurrentPricesAsync([watch], TestContext.Current.CancellationToken)).PriceOf(watch).Value
            .ShouldBe(Money.Vnd(9_000_000m));
    }

    [Fact]
    public void Checkout_reads_the_catalog_through_the_cache_without_knowing_it()
    {
        using var services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule().BuildServiceProvider();

        services.GetRequiredService<ICatalogPrices>().ShouldBeOfType<CachedCatalogPrices>();
    }

    private sealed class CountingCatalog(ICatalogPrices inner) : ICatalogPrices
    {
        public List<Sku[]> Requests { get; } = [];

        public Task<PriceList> GetCurrentPricesAsync(IEnumerable<Sku> skus, CancellationToken ct = default)
        {
            var asked = skus.ToArray();
            Requests.Add(asked);
            return inner.GetCurrentPricesAsync(asked, ct);
        }
    }
}
