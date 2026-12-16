using System.Reflection;
using System.Runtime.CompilerServices;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Domain.Tests.Common;

public class DomainEventConventionTests
{
    public static TheoryData<Type> DomainEvents()
    {
        var data = new TheoryData<Type>();
        foreach (var type in typeof(Order).Assembly.GetExportedTypes()
                     .Where(t => typeof(IDomainEvent).IsAssignableFrom(t) && !t.IsInterface))
            data.Add(type);
        return data;
    }

    [Fact]
    public void The_domain_defines_its_events() => DomainEvents().Count.ShouldBeGreaterThanOrEqualTo(5);

    [Theory]
    [MemberData(nameof(DomainEvents))]
    public void A_domain_event_is_named_in_the_past_tense(Type domainEvent) =>
        (domainEvent.Name.EndsWith("ed") || domainEvent.Name.EndsWith("Paid")).ShouldBeTrue(domainEvent.Name);

    [Theory]
    [MemberData(nameof(DomainEvents))]
    public void A_domain_event_cannot_be_changed_after_it_happened(Type domainEvent) =>
        domainEvent.GetProperties()
            .Where(p => p.SetMethod is { IsPublic: true } &&
                        !p.SetMethod.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
            .ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(DomainEvents))]
    public void A_domain_event_carries_ids_and_values_never_an_aggregate(Type domainEvent) =>
        domainEvent.GetProperties()
            .Where(p => p.PropertyType.BaseType is { IsGenericType: true } b && b.GetGenericTypeDefinition() == typeof(AggregateRoot<>))
            .ShouldBeEmpty();
}
