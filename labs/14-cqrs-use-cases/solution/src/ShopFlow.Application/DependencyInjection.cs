using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Domain services are stateless → one instance is enough.
        services.AddSingleton<PricingService>();
        services.AddSingleton<UnpaidOrdersPolicy>();

        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        // Lab 14: no more one line per handler — every command, query and domain-event handler in this assembly.
        services.AddHandlersFrom(typeof(DependencyInjection).Assembly);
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
