namespace ShopFlow.Legacy.Tests;

public class SmokeTests
{
    [Fact]
    public async Task Seeded_iPhone_has_one_unit_in_stock()
    {
        await using var app = new LegacyApp();
        (await app.StockOfAsync(LegacyApp.IPhoneId)).ShouldBe(1);
    }
}
