using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders.Shipping;
using ShopFlow.Ordering.Infrastructure;

namespace ShopFlow.Ordering.Application.Tests;

/// <summary>CQRS rules of ShopFlow's application layer, checked for every use case that exists now or later.</summary>
public class UseCaseConventionTests
{
    private static readonly Type[] AllTypes = typeof(DependencyInjection).Assembly.GetTypes();

    /// <summary>(request type, result type, open handler interface) for every command and query.</summary>
    public static TheoryData<Type, Type, Type> UseCases()
    {
        var data = new TheoryData<Type, Type, Type>();
        foreach (var type in AllTypes.Where(t => !t.IsAbstract))
        foreach (var contract in type.GetInterfaces().Where(i => i.IsGenericType))
        {
            if (contract.GetGenericTypeDefinition() == typeof(ICommand<>))
                data.Add(type, contract.GetGenericArguments()[0], typeof(ICommandHandler<,>));
            else if (contract.GetGenericTypeDefinition() == typeof(IQuery<>))
                data.Add(type, contract.GetGenericArguments()[0], typeof(IQueryHandler<,>));
        }
        return data;
    }

    [Fact]
    public void ShopFlow_has_commands_and_queries() => UseCases().Count.ShouldBeGreaterThanOrEqualTo(5);

    [Theory]
    [MemberData(nameof(UseCases))]
    public void Every_use_case_has_exactly_one_handler(Type request, Type result, Type handlerInterface)
    {
        var closed = handlerInterface.MakeGenericType(request, result);

        AllTypes.Count(closed.IsAssignableFrom).ShouldBe(1, $"{request.Name} needs exactly one {handlerInterface.Name}");

        using var services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule().BuildServiceProvider();
        services.CreateScope().ServiceProvider.GetService(closed).ShouldNotBeNull();
    }

    [Theory]
    [MemberData(nameof(UseCases))]
    public void Use_cases_never_return_domain_objects(Type request, Type result, Type handlerInterface)
    {
        _ = handlerInterface;
        var leaks = Flatten(result).Where(t => t.Assembly == typeof(Result).Assembly && !IsResultOrError(t)).ToList();

        leaks.ShouldBeEmpty($"{request.Name} returns domain types {string.Join(", ", leaks.Select(t => t.Name))} — return an id or a DTO");
    }

    [Theory]
    [MemberData(nameof(UseCases))]
    public void Commands_and_queries_are_immutable_records(Type request, Type result, Type handlerInterface)
    {
        _ = (result, handlerInterface);
        request.GetMethod("<Clone>$").ShouldNotBeNull($"{request.Name} should be a record");
        request.IsSealed.ShouldBeTrue();
    }

    private static bool IsResultOrError(Type t) =>
        t == typeof(Result) || t == typeof(Error) || (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Result<>));

    private static IEnumerable<Type> Flatten(Type type)
    {
        yield return type;
        foreach (var argument in type.IsGenericType ? type.GetGenericArguments() : [])
        foreach (var inner in Flatten(argument))
            yield return inner;
    }
}

public class InputValidationConventionTests
{
    public static TheoryData<Type> Commands()
    {
        var data = new TheoryData<Type>();
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes()
                     .Where(t => t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>))))
            data.Add(type);
        return data;
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public void Every_command_has_an_input_validator(Type command)
    {
        var validator = typeof(FluentValidation.IValidator<>).MakeGenericType(command);

        typeof(DependencyInjection).Assembly.GetTypes().ShouldContain(t => !t.IsAbstract && validator.IsAssignableFrom(t),
            $"{command.Name} has no validator");
    }
}

public class CarrierRegistrationTests
{
    /// <summary>
    /// Lab 22 — Open/Closed, kept honest: adding a carrier means a new strategy class in the Domain AND one keyed
    /// registration. Forget the registration and this test names the carrier.
    /// </summary>
    [Fact]
    public void Every_shipping_strategy_of_the_domain_is_registered_under_its_code()
    {
        using var services = new ServiceCollection().AddOrderingApplication().BuildServiceProvider();
        var strategies = typeof(IShippingFeeStrategy).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IShippingFeeStrategy).IsAssignableFrom(t));

        foreach (var type in strategies)
        {
            var code = ((IShippingFeeStrategy)Activator.CreateInstance(type)!).Carrier;
            services.GetKeyedService<IShippingFeeStrategy>(code).ShouldBeOfType(type, $"carrier '{code}' is not registered in AddOrderingApplication()");
        }
    }
}
