using System.Reflection;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Tests.Common;

public class IdentityTests
{
    [Fact]
    public void New_ids_are_guid_version_7()
    {
        OrderId.New().Value.Version.ShouldBe(7);
        CustomerId.New().Value.Version.ShouldBe(7);
    }

    [Fact]
    public void Guid_v7_starts_with_a_timestamp_so_later_ids_sort_after_earlier_ones()
    {
        // Two ids created in the SAME millisecond are not guaranteed to be ordered (the rest is random),
        // so the test uses explicit timestamps.
        var monday = Guid.CreateVersion7(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
        var tuesday = Guid.CreateVersion7(new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero));

        monday.CompareTo(tuesday).ShouldBeLessThan(0);
    }

    [Fact]
    public void Ids_are_values_two_ids_with_the_same_guid_are_equal()
    {
        var guid = Guid.CreateVersion7();
        new OrderId(guid).ShouldBe(new OrderId(guid));
    }

    [Fact]
    public void An_order_and_a_customer_with_the_same_guid_are_not_equal()
    {
        // Can only happen through `object`: the compiler already refuses OrderId == CustomerId.
        object orderId = new OrderId(Guid.Parse("0193f0aa-0000-7000-8000-000000000001"));
        object customerId = new CustomerId(Guid.Parse("0193f0aa-0000-7000-8000-000000000001"));

        orderId.ShouldNotBe(customerId);
    }

    [Fact]
    public void Order_is_an_entity_identified_by_an_OrderId() =>
        typeof(Order).IsSubclassOf(typeof(Entity<OrderId>)).ShouldBeTrue();

    [Fact]
    public void Two_orders_are_never_equal_just_because_their_content_is_equal()
    {
        Order Draft()
        {
            var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
            order.AddLine(new Sku("APP-PRO2"), new Quantity(1), Money.Vnd(5_000_000m));
            return order;
        }

        Draft().ShouldNotBe(Draft());
    }

    /// <summary>
    /// The domain never exposes a raw Guid: every id is strongly typed, so mixing them up is a compile error.
    /// (The id types themselves wrap a Guid, so they are excluded.)
    /// </summary>
    [Fact]
    public void The_domain_does_not_expose_raw_guids()
    {
        var offenders = new List<string>();
        foreach (var type in typeof(Order).Assembly.GetExportedTypes().Where(t => !t.Name.EndsWith("Id")))
        {
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                if (property.PropertyType == typeof(Guid))
                    offenders.Add($"{type.Name}.{property.Name}");

            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                if (method.ReturnType == typeof(Guid) || method.ReturnType == typeof(Task<Guid>) ||
                    method.GetParameters().Any(p => p.ParameterType == typeof(Guid)))
                    offenders.Add($"{type.Name}.{method.Name}()");
        }

        offenders.ShouldBeEmpty();
    }
}
