using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopFlow.BuildingBlocks.Application.Behaviors;

namespace ShopFlow.BuildingBlocks.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Lab 27: what every module shares — ONE dispatcher, ONE pipeline, ONE domain-event dispatcher. Each module calls
    /// this; TryAdd makes the second and third calls no-ops. Lab 29: integration events travel through Wolverine
    /// (ShopFlow.BuildingBlocks.Messaging), no longer through an in-process bus of our own.
    /// </summary>
    public static IServiceCollection AddBuildingBlocks(this IServiceCollection services)
    {
        services.TryAddScoped<IDispatcher, Dispatcher>();
        services.TryAddSingleton<IIsolatedDispatcher, IsolatedDispatcher>();   // Lab 37: long jobs, one scope per chunk
        services.TryAddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        // Lab 15: the pipeline around EVERY command and query. Order matters: first registered = outermost.
        //   Logging( Validation( ConcurrencyConflict( handler ) ) ) — registered once for all modules.
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>)));
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)));
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ConcurrencyConflictBehavior<,>)));
        return services;
    }

    private static readonly Type[] HandlerInterfaces =
    [
        // Lab 29: no IIntegrationEventHandler<> here — Wolverine creates those (ShopFlowMessaging.IncludeIntegrationEventHandlersFrom).
        typeof(ICommandHandler<,>), typeof(IQueryHandler<,>), typeof(IDomainEventHandler<>)
    ];

    /// <summary>Lab 14: registers each concrete class against every closed handler interface it implements (scoped).</summary>
    public static IServiceCollection AddHandlersFrom(this IServiceCollection services, Assembly assembly)
    {
        foreach (var type in assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
        foreach (var contract in type.GetInterfaces()
                     .Where(i => i.IsGenericType && HandlerInterfaces.Contains(i.GetGenericTypeDefinition())))
            services.AddScoped(contract, type);
        return services;
    }
}
