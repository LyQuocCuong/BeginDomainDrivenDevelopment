using System.Reflection;

namespace ShopFlow.Ordering.Tests;

/// <summary>
/// "Language lint": the public surface of the Ordering model must use the Ubiquitous Language agreed with
/// domain experts (docs/glossary-ordering.md), not developer jargon.
/// </summary>
public class UbiquitousLanguageTests
{
    private static readonly Assembly Ordering = typeof(AssemblyReference).Assembly;

    // Words a domain expert would never say about an order.
    private static readonly string[] TechnicalJargon =
        ["Process", "Handle", "Data", "Manager", "Info", "Flag", "Helper", "Util", "Amt", "Qty"];

    [Fact]
    public void Public_names_use_business_words_not_technical_jargon()
    {
        var offenders = PublicNames()
            .Where(name => TechnicalJargon.Any(word => name.Contains(word, StringComparison.Ordinal)))
            .ToList();

        offenders.ShouldBeEmpty($"Domain experts cannot read: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void The_ambiguous_word_confirmed_is_not_part_of_the_model()
    {
        // Sales: "confirmed" = the customer placed the order. Warehouse: "confirmed" = paid, ready to pick.
        // The glossary bans it in favour of precise words (Placed, AwaitingPayment, Paid).
        PublicNames().Where(n => n.Contains("Confirmed", StringComparison.Ordinal)).ShouldBeEmpty();
    }

    [Fact]
    public void Order_status_is_a_named_concept_not_a_magic_number()
    {
        var status = Ordering.GetType("ShopFlow.Ordering.OrderStatus");

        status.ShouldNotBeNull("Expected an OrderStatus type in ShopFlow.Ordering");
        status.IsEnum.ShouldBeTrue();
        Enum.GetNames(status).ShouldBe(["Draft", "AwaitingPayment", "Paid", "Cancelled"], ignoreOrder: true);
    }

    [Fact]
    public void Order_exposes_the_verbs_domain_experts_use()
    {
        var order = Ordering.GetType("ShopFlow.Ordering.Order");

        order.ShouldNotBeNull("Expected an Order type in ShopFlow.Ordering");
        var methods = order.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Select(m => m.Name).ToHashSet();
        methods.ShouldContain("AddLine");
        methods.ShouldContain("Place");
        methods.ShouldContain("ConfirmPayment");
        methods.ShouldContain("Cancel");
    }

    private static IEnumerable<string> PublicNames()
    {
        foreach (var type in Ordering.GetExportedTypes())
        {
            yield return type.Name;
            var members = type.GetMembers(BindingFlags.Public | BindingFlags.Instance |
                                          BindingFlags.Static | BindingFlags.DeclaredOnly);
            foreach (var member in members)
            {
                if (member is MethodBase { IsSpecialName: true }) continue; // property accessors, operators
                yield return member.Name;
                if (member is MethodInfo method)
                    foreach (var p in method.GetParameters())
                        yield return p.Name ?? "";
            }
        }
    }
}
