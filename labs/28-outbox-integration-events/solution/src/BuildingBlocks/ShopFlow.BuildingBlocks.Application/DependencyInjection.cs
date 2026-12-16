using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopFlow.BuildingBlocks.Application.Behaviors;

namespace ShopFlow.BuildingBlocks.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Lab 27: what every module shares — ONE dispatcher, ONE pipeline, ONE domain-event dispatcher, ONE in-process
    /// integration-event bus. Each module calls this; TryAdd makes the second and third calls no-ops.
    /// </summary>
    public static IServiceCollection AddBuildingBlocks(this IServiceCollection services)
    {
        services.TryAddScoped<IDispatcher, Dispatcher>();
        services.TryAddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.TryAddSingleton<IIntegrationEventBus, InProcessIntegrationEventBus>();

        // Lab 15: the pipeline around EVERY command and query. Order matters: first registered = outermost.
        //   Logging( Validation( ConcurrencyConflict( handler ) ) ) — registered once for all modules.
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>)));
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)));
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ConcurrencyConflictBehavior<,>)));
        return services;
    }

    /// <summary>
    /// Lab 28: relays ONE module's outbox in the background. The module registers its store as <typeparamref name="TStore"/>
    /// (a module-specific interface, so two modules' outboxes never collide in DI).
    /// </summary>
    public static IServiceCollection AddOutboxRelay<TStore>(this IServiceCollection services) where TStore : class, IOutboxStore
    {
        services.TryAddSingleton(OutboxOptions.Default);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<OutboxProcessor<TStore>>();
        services.AddHostedService<OutboxBackgroundService<TStore>>();
        return services;
    }

    private static readonly Type[] HandlerInterfaces =
    [
        typeof(ICommandHandler<,>), typeof(IQueryHandler<,>), typeof(IDomainEventHandler<>), typeof(IIntegrationEventHandler<>)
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
