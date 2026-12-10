using System.Reflection;
using NetArchTest.Rules;

namespace ShopFlow.Ordering.Tests;

/// <summary>The relationships drawn on the context map, enforced on the code.</summary>
public class ContextMapTests
{
    private static readonly Assembly Ordering = Assembly.Load("ShopFlow.Ordering");

    [Fact]
    public void Ordering_does_not_conform_to_Inventory_internal_model()
    {
        // Customer-Supplier + Open Host Service: Ordering consumes Inventory's Published Language only.
        var result = Types.InAssembly(Ordering)
            .ShouldNot().HaveDependencyOnAny("ShopFlow.Inventory.Domain", "ShopFlow.Inventory.InventoryApi")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Only_the_anti_corruption_layer_knows_the_payment_vendor()
    {
        var result = Types.InAssembly(Ordering)
            .That().DoNotResideInNamespace("ShopFlow.Ordering.AntiCorruption")
            .ShouldNot().HaveDependencyOn("PayGate.Sdk")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Ordering_references_Inventory_contracts_not_the_Inventory_project()
    {
        var referenced = Ordering.GetReferencedAssemblies().Select(a => a.Name).ToList();

        referenced.ShouldNotContain("ShopFlow.Inventory");
        referenced.ShouldContain("ShopFlow.Inventory.Contracts");
    }

    private static string Offenders(NetArchTest.Rules.TestResult result) =>
        "Offending types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
