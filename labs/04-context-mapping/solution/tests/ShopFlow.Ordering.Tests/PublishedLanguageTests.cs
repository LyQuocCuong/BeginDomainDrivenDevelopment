using System.Text.Json;
using NetArchTest.Rules;
using ShopFlow.Inventory.Contracts;

namespace ShopFlow.Ordering.Tests;

/// <summary>Consumer-side contract tests: Ordering pins down the shape of Inventory's Published Language it relies on.</summary>
public class PublishedLanguageTests
{
    [Fact]
    public void Stock_availability_v1_keeps_its_wire_format()
    {
        var json = JsonSerializer.Serialize(new StockAvailabilityV1("IP16-128", 1), JsonSerializerOptions.Web);

        json.ShouldBe("""{"sku":"IP16-128","availableQuantity":1}""");
    }

    [Fact]
    public void The_contract_does_not_leak_inventory_internals()
    {
        var result = Types.InAssembly(typeof(StockAvailabilityV1).Assembly)
            .ShouldNot().HaveDependencyOn("ShopFlow.Inventory.Domain")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }
}
