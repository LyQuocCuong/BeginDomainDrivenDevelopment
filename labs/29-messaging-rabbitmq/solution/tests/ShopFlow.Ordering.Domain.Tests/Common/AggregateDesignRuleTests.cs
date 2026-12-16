using System.Reflection;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Domain.Tests.TestSupport;

namespace ShopFlow.Ordering.Domain.Tests.Common;

/// <summary>Vaughn Vernon's aggregate rules, as executable checks.</summary>
public class AggregateDesignRuleTests
{
    private static readonly Type[] AggregateRoots = typeof(Order).Assembly.GetExportedTypes()
        .Where(t => !t.IsAbstract && IsEntity(t))
        .ToArray();

    /// <summary>Rule 3: reference other aggregates by identity — never hold the object (or a collection of them).</summary>
    [Fact]
    public void Aggregates_reference_each_other_only_by_identity()
    {
        var offenders =
            from root in AggregateRoots
            from field in root.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            let referenced = AggregateRoots.FirstOrDefault(other => other != root && Mentions(field.FieldType, other))
            where referenced is not null
            select $"{root.Name}.{field.Name} holds {referenced.Name}";

        offenders.ShouldBeEmpty();
    }

    [Fact]
    public void Order_refers_to_its_customer_by_CustomerId() =>
        typeof(Order).GetProperty("CustomerId")?.PropertyType.ShouldBe(typeof(CustomerId));

    [Fact]
    public void Cart_refers_to_its_customer_by_CustomerId() =>
        typeof(Cart).GetProperty("CustomerId")?.PropertyType.ShouldBe(typeof(CustomerId));

    /// <summary>Rule 2: design small aggregates — loading one should not drag a whole object graph along.</summary>
    [Fact]
    public void A_customer_is_a_handful_of_objects_not_her_whole_history()
    {
        // What a repository loads: an existing customer (Reconstitute), not a freshly registered one with a pending event.
        var customer = Customer.Reconstitute(CustomerId.New(), "Tran Linh", new Email("linh@example.com"));

        ObjectGraph.Count(customer).ShouldBeLessThanOrEqualTo(6);
    }

    [Fact]
    public void Adding_a_line_to_an_order_never_needs_the_other_orders_of_the_customer()
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("linh@example.com"));
        order.AddLine(new Sku("IP16-128"), new Quantity(1), Money.Vnd(25_000_000m));

        // Order + its lines, Money/Currency, Sku/Quantity/Email values … but no Customer, no other orders.
        ObjectGraph.Count(order).ShouldBeLessThanOrEqualTo(15);
    }

    private static bool IsEntity(Type type)
    {
        for (var t = type.BaseType; t is not null; t = t.BaseType)
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Entity<>))
                return true;
        return false;
    }

    private static bool Mentions(Type fieldType, Type aggregate) =>
        fieldType == aggregate ||
        (fieldType.IsGenericType && fieldType.GetGenericArguments().Any(a => Mentions(a, aggregate))) ||
        (fieldType.IsArray && Mentions(fieldType.GetElementType()!, aggregate));
}
