using System.Reflection;
using NetArchTest.Rules;

namespace ShopFlow.ArchitectureTests;

/// <summary>
/// The Dependency Rule of Clean Architecture: source code dependencies point only inwards.
/// Api → Infrastructure → Application → Domain. Domain depends on nothing.
/// </summary>
public class LayerDependencyTests
{
    private const string Domain = "ShopFlow.Domain";
    private const string Application = "ShopFlow.Application";
    private const string Infrastructure = "ShopFlow.Infrastructure";
    private const string Api = "ShopFlow.Api";

    // Loaded by name so this file compiles even before the layers exist (Lab 05 start).
    private static Assembly Layer(string name) => Assembly.Load(name);

    [Fact]
    public void Domain_does_not_depend_on_any_other_layer()
    {
        var result = Types.InAssembly(Layer(Domain))
            .ShouldNot().HaveDependencyOnAny(Application, Infrastructure, Api)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Domain_does_not_depend_on_frameworks()
    {
        var result = Types.InAssembly(Layer(Domain))
            .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore",
                "Microsoft.Extensions", "System.Net.Http", "System.Net.Mail")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Domain_project_references_no_other_ShopFlow_project()
    {
        Layer(Domain).GetReferencedAssemblies().Select(a => a.Name)
            .Where(n => n!.StartsWith("ShopFlow", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_api()
    {
        var result = Types.InAssembly(Layer(Application))
            .ShouldNot().HaveDependencyOnAny(Infrastructure, Api, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_api()
    {
        var result = Types.InAssembly(Layer(Infrastructure))
            .ShouldNot().HaveDependencyOn(Api)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Repository_ports_live_in_the_domain_and_adapters_in_infrastructure()
    {
        var port = Layer(Domain).GetType("ShopFlow.Domain.Ordering.IOrderRepository");
        port.ShouldNotBeNull();
        port.IsInterface.ShouldBeTrue();

        Layer(Infrastructure).GetTypes().ShouldContain(t => port.IsAssignableFrom(t) && !t.IsInterface);
    }

    private static string Offenders(NetArchTest.Rules.TestResult result) =>
        "Offending types: " + string.Join(", ", result.FailingTypeNames ?? []);
}

public class UnitOfWorkConventionTests
{
    /// <summary>
    /// Lab 16: a repository is a collection of aggregates — it adds and finds, it does not commit. One use case may
    /// touch several repositories; only IUnitOfWork decides when everything is written, in one transaction.
    /// </summary>
    [Fact]
    public void Repository_ports_have_no_save_method()
    {
        var saving = typeof(ShopFlow.Domain.Ordering.Order).Assembly.GetTypes()
            .Where(t => t.IsInterface && t.Name.EndsWith("Repository", StringComparison.Ordinal))
            .SelectMany(t => t.GetMethods().Where(m => m.Name.StartsWith("Save", StringComparison.Ordinal))
                .Select(m => $"{t.Name}.{m.Name}"));

        saving.ShouldBeEmpty();
    }
}

public class ReadSideConventionTests
{
    /// <summary>
    /// Lab 17: repositories load aggregates to CHANGE them. A query handler that injects a repository loads whole
    /// aggregates (and tracks them) just to read a few columns — it must use a read model instead.
    /// </summary>
    [Fact]
    public void Query_handlers_never_use_repositories()
    {
        var offenders = typeof(ShopFlow.Application.Abstractions.IDispatcher).Assembly.GetTypes()
            .Where(t => t.GetInterfaces().Any(i => i.IsGenericType &&
                                                   i.GetGenericTypeDefinition() == typeof(ShopFlow.Application.Abstractions.IQueryHandler<,>)))
            .SelectMany(t => t.GetConstructors().SelectMany(c => c.GetParameters())
                .Where(p => p.ParameterType.Name.EndsWith("Repository", StringComparison.Ordinal))
                .Select(p => $"{t.Name}({p.ParameterType.Name})"));

        offenders.ShouldBeEmpty();
    }
}

public class ApiLayerConventionTests
{
    /// <summary>
    /// Lab 19: endpoints translate HTTP ⇄ use cases. Touching aggregates, repositories or EF from an endpoint means
    /// business logic (or the domain model itself) is leaking into — or out through — the presentation layer.
    /// Only ShopFlow.Domain.Common (Result/Error) and error catalogs are allowed.
    /// </summary>
    [Fact]
    public void Endpoints_never_touch_aggregates_repositories_or_EF()
    {
        var result = Types.InAssembly(typeof(ShopFlow.Api.Endpoints.OrderEndpoints).Assembly)
            .That().ResideInNamespace("ShopFlow.Api.Endpoints")
            .ShouldNot().HaveDependencyOnAny(
                "ShopFlow.Domain.Ordering.Order", "ShopFlow.Domain.Ordering.IOrderRepository",
                "ShopFlow.Domain.Customers.Customer", "ShopFlow.Domain.Customers.ICustomerRepository",
                "ShopFlow.Domain.Carts", "ShopFlow.Infrastructure", "Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
