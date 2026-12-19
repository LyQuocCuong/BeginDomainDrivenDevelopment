using System.Reflection;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Domain.Tests.Common;

/// <summary>Domain services in ShopFlow are stateless and pure: no fields, nothing injected.</summary>
public class DomainServiceConventionTests
{
    public static TheoryData<Type> DomainServices() => new(typeof(PricingService), typeof(UnpaidOrdersPolicy));

    [Theory]
    [MemberData(nameof(DomainServices))]
    public void A_domain_service_is_stateless(Type service) =>
        service.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).ShouldBeEmpty();

    [Theory]
    [MemberData(nameof(DomainServices))]
    public void A_domain_service_does_not_reach_out_to_repositories(Type service) =>
        service.GetConstructors().ShouldAllBe(c => c.GetParameters().Length == 0);
}
