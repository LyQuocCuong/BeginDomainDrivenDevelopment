using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Behaviors;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.Ordering.Shipping;

namespace ShopFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Domain services are stateless → one instance is enough.
        services.AddSingleton<PricingService>();
        services.AddSingleton<UnpaidOrdersPolicy>();

        // Lab 22: one STRATEGY per carrier, keyed by the code clients send. A new carrier = a new class + one line here
        // (UseCaseConventionTests fails if a strategy of the Domain is not registered).
        services.AddKeyedSingleton<IShippingFeeStrategy, EcoPostShipping>(EcoPostShipping.Code);
        services.AddKeyedSingleton<IShippingFeeStrategy, FastLaneShipping>(FastLaneShipping.Code);
        // TODO Lab 22: CityNow (same day) is not registered yet — the convention test will tell you.
        services.AddSingleton<ShippingCarriers>();

        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        // Lab 14: no more one line per handler — every command, query and domain-event handler in this assembly.
        services.AddHandlersFrom(typeof(DependencyInjection).Assembly);

        // Lab 15: the pipeline around EVERY command and query. Order matters: first registered = outermost.
        //   Logging( Validation( handler ) ) → an invalid request is still logged, and never reaches the handler.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        // Lab 18: innermost — turns a concurrency conflict thrown by the unit of work into a 409 Result.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ConcurrencyConflictBehavior<,>));
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);   // Scoped by default (FluentValidation docs advise against Singleton)
        return services;
    }

    private static readonly Type[] HandlerInterfaces =
        [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>), typeof(IDomainEventHandler<>)];

    /// <summary>Registers each concrete class against every closed handler interface it implements (scoped).</summary>
    public static IServiceCollection AddHandlersFrom(this IServiceCollection services, Assembly assembly)
    {
        foreach (var type in assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
        foreach (var contract in type.GetInterfaces()
                     .Where(i => i.IsGenericType && HandlerInterfaces.Contains(i.GetGenericTypeDefinition())))
            services.AddScoped(contract, type);
        return services;
    }
}
