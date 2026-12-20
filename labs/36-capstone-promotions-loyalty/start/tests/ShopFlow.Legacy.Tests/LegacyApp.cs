using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ShopFlow.Legacy.Tests;

/// <summary>
/// Starts the real legacy app in memory with its own throw-away SQLite file,
/// so every test begins with the seeded data (iPhone stock = 1, AirPods stock = 10, coupon SALE10).
/// </summary>
public sealed class LegacyApp : WebApplicationFactory<ShopFlow.Legacy.LegacyEntryPoint>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"shopflow-legacy-{Guid.NewGuid():N}.db");

    public const int IPhoneId = 1;
    public const int AirPodsId = 2;
    public const int CableId = 3;

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Shop", $"Data Source={_dbPath};Pooling=False");

    public async Task<OrderDto> PlaceOrderAsync(int productId, int quantity, string? coupon = null)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/orders", new
        {
            customerEmail = "test@example.com",
            shippingAddress = "1 Le Loi, District 1, HCMC",
            couponCode = coupon,
            items = new[] { new { productId, quantity } },
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderDto>())!;
    }

    public async Task<int> StockOfAsync(int productId)
    {
        var products = await CreateClient().GetFromJsonAsync<List<ProductDto>>("/api/products");
        return products!.Single(p => p.Id == productId).Stock;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try { File.Delete(_dbPath); } catch (IOException) { /* best effort */ }
    }
}

public record ProductDto(int Id, string Sku, string Name, decimal Price, int Stock);
public record OrderDto(int Id, string Status, decimal ShippingFee, decimal Total, string? CouponCode);
