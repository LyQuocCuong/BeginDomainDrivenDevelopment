using System.Reflection;
using NetArchTest.Rules;

namespace ShopFlow.Monolith.Tests;

/// <summary>
/// Bounded contexts as namespaces: each context owns its model and must not reach into another context's model.
/// Only the Shared Kernel (the SKU) is shared. Composition across contexts happens outside them (Storefront).
/// </summary>
public class BoundedContextTests
{
    private static readonly Assembly Monolith = typeof(AssemblyReference).Assembly;

    private static readonly string[] Contexts =
        ["ShopFlow.Catalog", "ShopFlow.Pricing", "ShopFlow.Inventory", "ShopFlow.Shipping"];

    public static TheoryData<string> AllContexts => new(Contexts);

    [Theory]
    [MemberData(nameof(AllContexts))]
    public void A_context_does_not_depend_on_another_context(string context)
    {
        var others = Contexts.Where(c => c != context).ToArray();

        var result = Types.InAssembly(Monolith)
            .That().ResideInNamespace(context)
            .ShouldNot().HaveDependencyOnAny(others)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void No_context_uses_a_shared_god_model()
    {
        var result = Types.InAssembly(Monolith)
            .ShouldNot().HaveDependencyOn("ShopFlow.Common")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Each_context_has_its_own_model_of_the_product()
    {
        string[] expected =
        [
            "ShopFlow.Catalog.Product",
            "ShopFlow.Pricing.PriceListEntry",
            "ShopFlow.Inventory.StockItem",
            "ShopFlow.Shipping.ShippableItem",
        ];

        expected.Where(name => Monolith.GetType(name) is null).ShouldBeEmpty();
    }

    private static string Offenders(NetArchTest.Rules.TestResult result) =>
        "Offending types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
