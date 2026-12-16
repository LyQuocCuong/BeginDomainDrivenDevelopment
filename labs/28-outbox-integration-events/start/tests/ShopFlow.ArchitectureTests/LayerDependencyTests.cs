using System.Reflection;
using NetArchTest.Rules;

namespace ShopFlow.ArchitectureTests;

/// <summary>
/// The Dependency Rule of Clean Architecture: source code dependencies point only inwards.
/// Bootstrapper → Infrastructure → Application → Domain. Domain depends on nothing but the building blocks.
/// Lab 27: the same rules hold INSIDE EVERY MODULE that has layers (Ordering, Inventory) — hence the theories.
/// </summary>
public class LayerDependencyTests
{
    private const string Api = "ShopFlow.Bootstrapper";

    public static TheoryData<string> LayeredModules => ["Ordering", "Inventory"];

    // Loaded by name so this file compiles even before the layers exist (Lab 05 start).
    private static Assembly Layer(string name) => Assembly.Load(name);

    private static string Domain(string module) => $"ShopFlow.{module}.Domain";
    private static string Application(string module) => $"ShopFlow.{module}.Application";
    private static string Infrastructure(string module) => $"ShopFlow.{module}.Infrastructure";

    [Theory, MemberData(nameof(LayeredModules))]
    public void Domain_does_not_depend_on_any_other_layer(string module)
    {
        var result = Types.InAssembly(Layer(Domain(module)))
            .ShouldNot().HaveDependencyOnAny(Application(module), Infrastructure(module), Api)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Theory, MemberData(nameof(LayeredModules))]
    public void Domain_does_not_depend_on_frameworks(string module)
    {
        var result = Types.InAssembly(Layer(Domain(module)))
            .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore",
                "Microsoft.Extensions", "System.Net.Http", "System.Net.Mail")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    /// <summary>Lab 27: a domain project may only use the building blocks (base classes, Shared Kernel values).</summary>
    [Theory, MemberData(nameof(LayeredModules))]
    public void Domain_project_references_only_the_building_blocks(string module)
    {
        Layer(Domain(module)).GetReferencedAssemblies().Select(a => a.Name)
            .Where(n => n!.StartsWith("ShopFlow", StringComparison.Ordinal))
            .ShouldBeSubsetOf(["ShopFlow.BuildingBlocks.Domain", "ShopFlow.SharedKernel"]);
    }

    [Theory, MemberData(nameof(LayeredModules))]
    public void Application_does_not_depend_on_infrastructure_or_api(string module)
    {
        var result = Types.InAssembly(Layer(Application(module)))
            .ShouldNot().HaveDependencyOnAny(Infrastructure(module), Api, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Theory, MemberData(nameof(LayeredModules))]
    public void Infrastructure_does_not_depend_on_api(string module)
    {
        var result = Types.InAssembly(Layer(Infrastructure(module)))
            .ShouldNot().HaveDependencyOn(Api)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Offenders(result));
    }

    [Fact]
    public void Repository_ports_live_in_the_domain_and_adapters_in_infrastructure()
    {
        var port = Layer(Domain("Ordering")).GetType("ShopFlow.Ordering.Domain.Orders.IOrderRepository");
        port.ShouldNotBeNull();
        port.IsInterface.ShouldBeTrue();

        Layer(Infrastructure("Ordering")).GetTypes().ShouldContain(t => port.IsAssignableFrom(t) && !t.IsInterface);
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
        var saving = new[] { typeof(ShopFlow.Ordering.Domain.Orders.Order).Assembly, Assembly.Load("ShopFlow.Inventory.Domain") }
            .SelectMany(a => a.GetTypes())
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
        // Lab 27: every module's application layer (the handlers moved out of the building blocks).
        var offenders = new[] { "ShopFlow.Ordering.Application", "ShopFlow.Inventory.Application" }
            .SelectMany(name => Assembly.Load(name).GetTypes())
            .Where(t => t.GetInterfaces().Any(i => i.IsGenericType &&
                                                   i.GetGenericTypeDefinition() == typeof(ShopFlow.BuildingBlocks.Application.IQueryHandler<,>)))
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
    /// Only ShopFlow.BuildingBlocks.Domain (Result/Error) and error catalogs are allowed.
    /// </summary>
    [Fact]
    public void Endpoints_never_touch_aggregates_repositories_or_EF()
    {
        var result = Types.InAssembly(typeof(ShopFlow.Bootstrapper.Endpoints.OrderEndpoints).Assembly)
            .That().ResideInNamespace("ShopFlow.Bootstrapper.Endpoints")
            .ShouldNot().HaveDependencyOnAny(
                "ShopFlow.Ordering.Domain.Orders.Order", "ShopFlow.Ordering.Domain.Orders.IOrderRepository",
                "ShopFlow.Ordering.Domain.Customers.Customer", "ShopFlow.Ordering.Domain.Customers.ICustomerRepository",
                "ShopFlow.Ordering.Domain.Carts", "ShopFlow.Ordering.Infrastructure", "Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
